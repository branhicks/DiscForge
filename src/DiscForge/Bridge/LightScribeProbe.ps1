param([ValidateSet("drives","status")][string]$Mode="drives",[uint32]$Index=0,[string]$DrivePath="")
$ErrorActionPreference="Stop"
Add-Type -TypeDefinition @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class LS {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] public static extern bool SetDllDirectory(string path);
 [DllImport("LSPrintAPI.dll",CallingConvention=CallingConvention.Cdecl)] public static extern int get_drive_count(out uint n);
 [DllImport("LSPrintAPI.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] public static extern int get_drive_path(uint i,StringBuilder s,uint n);
 [DllImport("LSPrintAPI.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] public static extern int get_drive_display_name(uint i,StringBuilder s,uint n);
 [DllImport("LSPrintAPI.dll",CallingConvention=CallingConvention.Cdecl)] public static extern int get_drive_status(uint i,out int s);
 [DllImport("LSPrintAPI.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] public static extern int get_print_status(uint i,out int code,out uint copy,out uint total,out uint percent,out uint seconds,StringBuilder status,uint statusSize,StringBuilder time,uint timeSize);
}
"@
$dll=(Get-ItemProperty 'HKLM:\SOFTWARE\LightScribe').LSPrintAPI
if(!(Test-Path -LiteralPath $dll -PathType Leaf)){throw "LightScribe runtime missing"}
if(![LS]::SetDllDirectory((Split-Path $dll))){throw "Cannot locate runtime"}
[uint32]$n=0
if([LS]::get_drive_count([ref]$n) -ne 0 -or $n -gt 32){throw "Drive enumeration failed"}
if($Mode -eq "drives"){
 $drives=@(for([uint32]$i=0;$i -lt $n;$i++){
 $path=New-Object Text.StringBuilder 256; $name=New-Object Text.StringBuilder 512; [int]$state=-1
 if([LS]::get_drive_path($i,$path,256) -ne 0){continue}
 if([LS]::get_drive_display_name($i,$name,512) -ne 0){continue}
 if([LS]::get_drive_status($i,[ref]$state) -ne 0){continue}
 @{index=$i;path=$path.ToString();name=$name.ToString();state=$state}
 })
 ConvertTo-Json -InputObject $drives -Compress
}else{
 if($Index -ge $n){throw "Drive no longer available"}
 $actual=New-Object Text.StringBuilder 256
 if([LS]::get_drive_path($Index,$actual,256) -ne 0 -or $actual.ToString() -ne $DrivePath){throw "Drive selection changed; refresh first"}
 [int]$code=0;[uint32]$copy=0;[uint32]$total=0;[uint32]$percent=0;[uint32]$seconds=0
 $status=New-Object Text.StringBuilder 512;$time=New-Object Text.StringBuilder 256
 $r=[LS]::get_print_status($Index,[ref]$code,[ref]$copy,[ref]$total,[ref]$percent,[ref]$seconds,$status,512,$time,256)
 @{result=$r;code=$code;copy=$copy;total=$total;percent=$percent;seconds=$seconds;status=$status.ToString();time=$time.ToString()} | ConvertTo-Json -Compress
}
