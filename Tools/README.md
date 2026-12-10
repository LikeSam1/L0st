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

La scene `TechnicalPreview` inclut le monde deterministe 4 x 1 x 4 chunks, une zone d'usine a construire et les references de build. Les deplacements sont WASD par defaut; Echap ouvre pause/reglages pour choisir QWERTY (WASD) ou AZERTY (ZQSD), avec sauvegarde automatique, et le bouton Quitter arrete le Play Mode ou ferme la build. Tu disposes de 8 minerais de fer au depart: chaque convoyeur coute 1 et la machine 4; ce stock suffit pour construire toute la ligne. B bascule entre construction et production; en construction, 1 choisit le convoyeur, 2 la machine, T tourne l'element vise, F le pose et X le retire en remboursant son cout. Installe quatre convoyeurs sur les dalles bleues et la machine sur la dalle jaune terminale; toutes les fleches doivent pointer vers la machine. En mode production, approche-toi du gisement et appuie sur E, suis le minerai jusqu'a la machine puis recupere la piece a la sortie avec E; les pieces recuperees s'ajoutent a l'inventaire. Souris pour regarder, Space pour sauter, Shift pour accelerer, clic gauche/droit pour placer/supprimer des blocs, R pour recolorer, F5/F9 pour sauvegarder/charger et F8 pour le benchmark. Le benchmark execute un echauffement puis cinq repetitions et journalise les medianes de generation et maillage avec le seed, les dimensions, les faces et triangles. Les builds sont ignorees par Git.
