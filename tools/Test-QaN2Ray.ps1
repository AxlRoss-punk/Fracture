<# Prueba geometría y momentos observados del arnés. No ejecuta Unity ni acredita D-047. #>
[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(!$OutputDirectory -or (Test-Path -LiteralPath $OutputDirectory)){throw 'Se requiere salida nueva'}
$null=New-Item -ItemType Directory -Path $OutputDirectory
$root=if($PSScriptRoot){Split-Path -Parent $PSScriptRoot}else{(Get-Location).Path}
$source=[IO.File]::ReadAllText((Join-Path $root 'Assets/01_Scripts/QA/N2QaRay.cs'))
$source+="`n"+[IO.File]::ReadAllText((Join-Path $root 'Assets/01_Scripts/QA/N2QaSignalWatch.cs'))
$tests=@'
namespace Fracture.QA {
    public static class N2QaRaySynthetic {
        public static int Run() {
            int count=0; double at;
            Check(N2QaRay.Box(0,0,-10,0,0,1,.5,.5,.5,out at) && System.Math.Abs(at-9.5)<1e-9, ref count);
            Check(!N2QaRay.Box(2,0,-10,0,0,1,.5,.5,.5,out at), ref count);
            Check(!N2QaRay.Box(0,0,-10,0,0,-1,.5,.5,.5,out at), ref count);
            Check(!N2QaRay.Box(0,0,0,0,0,1,.5,.5,.5,out at), ref count);
            Check(!N2QaRay.Box(0,0,-10,0,0,0,.5,.5,.5,out at), ref count);
            Check(N2QaRay.Box(0,0,-5,0,0,.5,.5,.5,.5,out at) && System.Math.Abs(at-9)<1e-9, ref count);
            Check(N2QaRay.Box(-10,0,0,1,0,0,.5,.5,.5,out at) && System.Math.Abs(at-9.5)<1e-9, ref count);
            Check(N2QaRay.Box(0,-10,0,0,1,0,.5,.5,.5,out at) && System.Math.Abs(at-9.5)<1e-9, ref count);
            Check(N2QaRay.Box(.5,0,-10,0,0,1,.5,.5,.5,out at), ref count);
            Check(!N2QaRay.Box(.5001,0,-10,0,0,1,.5,.5,.5,out at), ref count);
            Check(!N2QaRay.Box(0,0,-10,0,0,1,0,.5,.5,out at), ref count);
            // M1 vista desde el Cliente de S-6: caja antes que el suelo, aunque no esté registrada en PhysX.
            double ox=.71484375-2, oy=1.579999924-.5, oz=4.9267578125-10;
            double length=System.Math.Sqrt(ox*ox+oy*oy+oz*oz);
            double dx=-ox/length, dy=-oy/length, dz=-oz/length;
            Check(N2QaRay.Box(ox,oy,oz,dx,dy,dz,.5,.5,.5,out at) && at < 1.579999924/-dy, ref count);
            // Caja rotada: probar en su espacio local, no usar su AABB mundial como aproximación.
            Check(!N2QaRay.Box(1,0,-1,0,0,1,.1,.5,2,out at), ref count);
            Check(!N2QaRay.Box(double.NaN,0,-10,0,0,1,.5,.5,.5,out at), ref count);
            var duration = new N2QaSignalWatch("S1", "duracion");
            Check(duration.Advance(false,false)==null && !duration.Complete, ref count);
            Check(duration.Advance(true,false)=="duracion-adherido", ref count);
            Check(duration.Advance(true,false)==null && duration.Target=="S1", ref count);
            Check(duration.Advance(false,false)=="duracion-vencido" && duration.Complete, ref count);
            Check(duration.Advance(false,false)==null, ref count);
            var impact = new N2QaSignalWatch("S2", "impacto");
            Check(impact.Advance(true,false)=="antes-impacto", ref count);
            Check(impact.Advance(false,false)==null && !impact.Complete, ref count);
            Check(impact.Advance(false,true)=="neutralizado" && impact.Complete && impact.Target=="S2", ref count);
            Check(impact.Advance(false,true)==null, ref count);
            var missed = new N2QaSignalWatch("S2", "impacto");
            Check(missed.Advance(false,true)=="neutralizado" && missed.Complete, ref count);
            return count;
        }
        private static void Check(bool value, ref int count) {
            if(!value) throw new System.Exception("FALLA geometria sintetica #"+(count+1)); ++count;
        }
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$tests)
$count=[Fracture.QA.N2QaRaySynthetic]::Run()
@{resultado='PASA';pruebas=$count;tipo='geometria-y-momentos-sinteticos-sin-Unity'} | ConvertTo-Json |
    Set-Content -LiteralPath (Join-Path $OutputDirectory 'pruebas-ray.json') -Encoding UTF8
Write-Output "PASA: $count pruebas de geometria y momentos QA. No verificado en Unity."
