# Outils de validation

Unity Hub et Unity Editor doivent d'abord etre installes. Dans Hub, choisir Unity 6.3 LTS `6000.3.30f1` et le module **Windows Build Support (Mono)**, puis ouvrir le dossier `MekaSim` et attendre la fin de l'import des packages.

Depuis PowerShell, lancer les tests EditMode:

```powershell
$project = "C:\Users\samou\Documents\Projets\MekaSim"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force "$project\TestResults", "$project\Logs" | Out-Null
$arguments = @("-batchmode", "-projectPath", $project, "-runTests", "-testPlatform", "EditMode",
    "-testResults", "$project\TestResults\EditMode.xml", "-logFile", "$project\Logs\EditMode.log")
$testRun = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
if ($testRun.ExitCode -ne 0) { throw "EditMode tests failed with exit code $($testRun.ExitCode)." }
```

Le rapport est produit dans `TestResults\EditMode.xml`; le journal Unity dans `Logs\EditMode.log`.

Pour produire une build Windows x64 dans le chemin valide:

```powershell
$build = "$project\Build\Windows\VoxelPrototype\MekaSim.exe"
$arguments = @("-batchmode", "-quit", "-projectPath", $project, "-buildWindowsPlayer", $build,
    "-logFile", "$project\Logs\WindowsBuild.log")
$buildRun = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
if ($buildRun.ExitCode -ne 0) { throw "Windows build failed with exit code $($buildRun.ExitCode)." }
```

La scene `TechnicalPreview` inclut le monde deterministe 4 x 1 x 4 chunks et les references de build. Controles: WASD/souris avec collision, Space pour sauter, Shift pour accelerer, clic gauche pour poser, clic droit pour supprimer, R pour recolorer, F5/F9 pour sauvegarder/charger, F8 pour le benchmark, Echap pour liberer le curseur. Le benchmark execute un echauffement puis cinq repetitions et journalise les medianes de generation et maillage avec le seed, les dimensions, les faces et triangles. Les builds sont ignorees par Git.
