# MekaSim

Socle technique initial d'un prototype PC Windows sous Unity, C# et URP. Le projet est organise pour separer les contrats de simulation des futurs systemes de jeu.

## Etat de cette base

- Cible technique : Unity 6.3 LTS `6000.3.30f1` et URP `17.3.0`.
- Le manifeste Unity epingle URP et le Unity Test Framework; aucun package tiers supplementaire n'est ajoute.
- `VoxelSystem` genere deterministement un terrain simple et gere un monde borne de 4 x 1 x 4 chunks de 16x16x16; `VoxelRendering` masque les faces entre chunks et gere le joueur avec collisions.
- Les modifications sont sauvegardees localement au format versionne (F5 pour sauvegarder, F9 pour charger); F8 lance le benchmark reproductible de generation et maillage.
- Le prototype n'inclut pas de maillage greedy, streaming, monde infini ni reseau.
- Aucune recette, machine, meka jouable, transport reseau ou serveur n'est implemente.
- Le chisel 16x16x16 reste un outil pour les pieces techniques, l'outillage, certaines decorations et les details fins; il n'est pas le modele du monde.
- La progression vise les chaines d'usinage et l'interdependance des recettes dans un esprit GT:NH.
- Le code source actuel est sous GPL-3.0-only; les creations graphiques et sonores originales sont sous CC-BY-SA-4.0. Le futur code specifique au serveur sera sous AGPL-3.0-only. Voir `LICENSE` pour les liens canoniques et les limites de portee.

## Ouverture

Installer Unity Hub puis une version Unity 6.3 LTS avec **Windows Build Support (Mono)**. Ouvrir le dossier `MekaSim` dans Hub. Le Package Manager telecharge URP et le Unity Test Framework selon `Packages/manifest.json`; le premier chargement configure les parametres de base et cree l'asset URP dans `Assets/Settings`.

La version cible est epinglee dans `ProjectSettings/ProjectVersion.txt`; elle devra etre installee dans Unity Hub avant ouverture. Garder les fichiers `.meta` et les parametres Unity versionnes.

## Verification

Dans Unity, ouvrir **Window > General > Test Runner**, choisir **EditMode**, puis executer les tests. La scene `Assets/Scenes/TechnicalPreview.unity` genere 16 chunks de terrain, un eclairage, un joueur avec collisions et le HUD FPS/temps de frame/memoire.

En jeu: WASD pour se deplacer avec collision, souris pour regarder, Espace pour sauter, Shift pour accelerer, clic gauche pour poser, clic droit pour supprimer, R pour recolorer, F5/F9 pour sauvegarder/charger, F8 pour mesurer generation et maillage, et Echap pour liberer le curseur.

Pour reconstruire, ouvrir **File > Build Profiles**, choisir **Windows**, verifier que `TechnicalPreview` est incluse et lancer **Build** vers `Build/Windows`. La build validee est `Build/Windows/VoxelPrototype/MekaSim.exe`; les artefacts de build sont ignores par Git. Les commandes sont dans `Tools/README.md`.

## Structure

- `Assets/Scripts/Common` : valeurs partagees de simulation.
- `Assets/Scripts/GameState` : frontiere de tick deterministe et contrat de systeme.
- `Assets/Scripts/Network` : contrat d'entree de commandes autoritaires, sans transport.
- `Assets/Scripts/VoxelSystem` : assembly pure C# avec chunks 16x16x16, terrain deterministe, monde borne, edition et codec de sauvegarde sans dependance Unity.
- `Assets/Scripts/VoxelRendering` : meshing tenant compte des voisins, vue du monde, joueur avec collisions, interaction, sauvegarde locale et benchmark.
- `Assets/Scripts/FactorySystem`, `MekaSystem` : assemblies isolees, sans logique de domaine.
- `Assets/Scripts/Diagnostics` : HUD technique.
- `Assets/Tests/EditMode` : tests d'architecture, generation deterministe, limites inter-chunks, collision, sauvegarde/chargement, meshing, interaction et benchmark.
- `Assets/Scenes`, `Prefabs`, `Materials`, `Settings`, `Documentation`, `Runtime` : emplacements du socle.
- `Tools` : scripts/outils de developpement a venir.

Le contrat et les limites du prototype voxel sont decrits dans `Documentation/voxel-prototype.md`.

## Git et licences

Le dossier est initialise en depot Git local et Git LFS y est configure (filtres et hook pre-push) pour les formats binaires courants; les scenes, prefabs, materiaux, scripts et metadonnees Unity restent en texte. Aucun commit n'est cree par ce socle.

Les perimetres et les textes officiels des licences sont references dans `LICENSE`. Le document `Documentation/MekaSim-Document-de-conception-V0.2.pdf` a ete redige par le proprietaire du projet avec l'assistance de Claude; aucune licence distincte n'y est declaree. Les assets tiers conservent leurs droits et licences propres.
