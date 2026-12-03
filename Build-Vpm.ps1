$ErrorActionPreference='Stop'
$root=$PSScriptRoot
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dist=Join-Path $root 'dist'
$docs=Join-Path $root 'docs'
[IO.Directory]::CreateDirectory($dist)|Out-Null
[IO.Directory]::CreateDirectory($docs)|Out-Null
$repo='moyokurumi/moyoyasan-vpm'
$pagesHome='https://moyokurumi.github.io/moyoyasan-vpm/'
function WriteJson($path,$obj){[IO.File]::WriteAllText($path,($obj | ConvertTo-Json -Depth 30)+[Environment]::NewLine)}
$listing=[ordered]@{name='Moyoyasan VPM'; id='com.moyoyasan.vpm'; author='Moyoyasan'; url=($pagesHome+'index.json'); packages=[ordered]@{}}
foreach($dir in Get-ChildItem -LiteralPath (Join-Path $root 'packages') -Directory) {
 $mf=Join-Path $dir.FullName 'package.json'
 $m=Get-Content -LiteralPath $mf -Raw | ConvertFrom-Json -AsHashtable
 if($m.name -ne $dir.Name -or $m.version -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$'){throw "Bad package manifest: $mf"}
 $name="$($m.name)-$($m.version).zip"
 $expected="https://github.com/$repo/releases/download/$($m.name)-v$($m.version)/$name"
 if($m.url -ne $expected){throw "Update the package URL to $expected"}
 $z=Join-Path $dist $name
 if(!(Test-Path -LiteralPath $z)){[IO.Compression.ZipFile]::CreateFromDirectory($dir.FullName,$z,[IO.Compression.CompressionLevel]::Optimal,$false)}
}
foreach($z in Get-ChildItem -LiteralPath $dist -Filter '*.zip' -File) {
 $zip=[IO.Compression.ZipFile]::OpenRead($z.FullName)
 try{
  $entry=$zip.GetEntry('package.json');if(!$entry){throw "Missing root package.json in $($z.Name)"}
  $reader=[IO.StreamReader]::new($entry.Open());try{$m=$reader.ReadToEnd() | ConvertFrom-Json -AsHashtable}finally{$reader.Dispose()}
  if($z.Name -ne "$($m.name)-$($m.version).zip"){throw "Archive identity mismatch: $($z.Name)"}
  $m.zipSHA256=(Get-FileHash -LiteralPath $z.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
  if(!$listing.packages.Contains($m.name)){$listing.packages[$m.name]=[ordered]@{versions=[ordered]@{}}}
  $listing.packages[$m.name].versions[$m.version]=$m
 }finally{$zip.Dispose()}
}
WriteJson (Join-Path $docs 'index.json') $listing
Write-Output "$($listing.packages.Count) package(s); $(Join-Path $docs 'index.json')"
