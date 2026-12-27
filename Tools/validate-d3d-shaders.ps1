param(
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor'
)
# Standalone D3D11 checks of the shader entry points. Unity still needs to
# validate its generated variants and Android backends in the Editor.
$ErrorActionPreference='Stop'
if(-not ('D3DShaderCheck' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class D3DShaderCheck {
    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBlob { [PreserveSig] IntPtr GetBufferPointer(); [PreserveSig] UIntPtr GetBufferSize(); }
    [DllImport("d3dcompiler_47.dll", CharSet=CharSet.Ansi)]
    static extern int D3DCompile(byte[] src, UIntPtr size, string name, IntPtr defines,
        IntPtr include, string entry, string target, uint flags, uint flags2,
        out IBlob code, out IBlob errors);
    public static string Compile(string source,string name,string entry,string target) {
        byte[] bytes=Encoding.UTF8.GetBytes(source);
        IBlob code=null,errors=null;
        try {
            int hr=D3DCompile(bytes,(UIntPtr)bytes.Length,name,IntPtr.Zero,new IntPtr(1),
                entry,target,4096,0,out code,out errors);
            string message=errors==null?"":Marshal.PtrToStringAnsi(errors.GetBufferPointer());
            if(hr<0) throw new Exception(entry+" "+target+": "+message+" ("+hr+")");
            return message;
        } finally {
            if(code!=null) Marshal.ReleaseComObject(code);
            if(errors!=null) Marshal.ReleaseComObject(errors);
        }
    }
}
'@
}
$root=Split-Path $PSScriptRoot -Parent
$include=(Join-Path $UnityEditor 'Data/Resources/CGIncludes/UnityCG.cginc').Replace('\','/')
$prefix="#define SHADER_API_D3D11 1`n#define SHADER_TARGET 30`n#define UNITY_VERSION 600007`n"
foreach($name in @('Cinematic','WetReflection','FogBeam')) {
    $path=Join-Path $root "Assets/Resources/Rendering/$name.shader"
    $source=Get-Content -LiteralPath $path -Raw
    $common=''
    if($source -match '(?s)CGINCLUDE(.*?)ENDCG') { $common=$Matches[1] }
    foreach($block in [regex]::Matches($source,'(?s)CGPROGRAM(.*?)ENDCG')) {
        $body=$block.Groups[1].Value
        $vertex=[regex]::Match($body,'#pragma\s+vertex\s+(\w+)').Groups[1].Value
        $fragment=[regex]::Match($body,'#pragma\s+fragment\s+(\w+)').Groups[1].Value
        $hlsl=$prefix+($common+"`n"+$body).Replace('"UnityCG.cginc"',('"'+$include+'"'))
        $hlsl=[regex]::Replace($hlsl,'(?m)^\s*#pragma[^\r\n]*','')
        foreach($stage in @(@($vertex,'vs_4_0'),@($fragment,'ps_4_0'))) {
            $compilerName=Join-Path $UnityEditor 'Data/Resources/CGIncludes/validation.hlsl'
            $warning=[D3DShaderCheck]::Compile($hlsl,$compilerName,$stage[0],$stage[1])
            Write-Output "$name $($stage[0]) $($stage[1]) OK"
            if($warning) { Write-Output $warning }
        }
    }
}
