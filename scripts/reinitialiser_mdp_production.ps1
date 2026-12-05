# Mot de passe oublie : donne un nouveau mot de passe a un compte de l'administration, sur la base
# de PRODUCTION (Neon), depuis ce PC.
#
#   powershell -ExecutionPolicy Bypass -File scripts\reinitialiser_mdp_production.ps1 -Hote <hote Neon sans -pooler>
#
# Le mot de passe de cemac_app (Neon), puis l'e-mail du compte et son nouveau mot de passe sont saisis
# (les mots de passe masques). La chaine de connexion ne vit que dans ce processus : ni a l'ecran, ni dans
# l'historique, ni dans un fichier. Les sessions ouvertes du compte sont fermees.
# L'API est compilee a part (dossier temporaire) : l'API locale peut rester lancee.
# (Fichier en ASCII : Windows PowerShell 5.1 lit mal l'UTF-8 sans BOM.)

param([Parameter(Mandatory = $true)][string]$Hote)

$ErrorActionPreference = 'Stop'
$api = Join-Path $PSScriptRoot '..\src\CemacBourseCalc.Api'
$sortie = Join-Path $env:TEMP 'cemac-bourse-calc-reinitialisation'

# Depuis la racine du depot : son global.json choisit le bon SDK .NET, d'ou que le script soit lance.
Push-Location (Join-Path $PSScriptRoot '..')
try { dotnet build $api -c Release -o $sortie -v q --nologo }
finally { Pop-Location }
if ($LASTEXITCODE -ne 0) { throw 'La compilation a echoue (voir le message ci-dessus).' }

$securise = Read-Host -AsSecureString 'Mot de passe du compte cemac_app sur Neon'
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securise)
try {
    $mdp = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    $mdpEchappe = "'" + $mdp.Replace("'", "''") + "'"
    $env:ConnectionStrings__CemacBourseCalc = "Host=$Hote;Port=5432;Database=cemac_bourse_calc;Username=cemac_app;Password=$mdpEchappe;SSL Mode=Require;Channel Binding=Require"
    $env:ASPNETCORE_ENVIRONMENT = 'Production'
    dotnet (Join-Path $sortie 'CemacBourseCalc.Api.dll') reinitialiser-mdp
    if ($LASTEXITCODE -ne 0) { throw 'Le mot de passe n''a pas ete change (voir le message ci-dessus).' }
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    Remove-Item Env:ConnectionStrings__CemacBourseCalc, Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Variable mdp, mdpEchappe -ErrorAction SilentlyContinue
}
