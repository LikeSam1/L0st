# Prototype de monde voxel

## Perimetre

`MekaSim.VoxelSystem` fournit un modele de donnees C# independant d'Unity pour des chunks denses de 16 x 16 x 16 blocs. `MekaSim.VoxelRendering`, separe du modele, produit les maillages Unity et gere l'interaction de la scene. Le preview est un monde local borne de 4 x 1 x 4 chunks; ce n'est pas encore un monde infini ou streamable.

- Un chunk contient 4096 identifiants de bloc sur un octet chacun.
- L'identifiant `0` represente l'air; les autres valeurs sont reservees aux contenus definis ulterieurement.
- L'ordre canonique de stockage est `x + 16 * (y + 16 * z)`: X varie le plus rapidement, puis Y, puis Z.
- Les coordonnees de chunk sont des entiers et ne dependent d'aucun type Unity. Le preview couvre 64 x 16 x 64 cellules.
- `VoxelTerrainGenerator` calcule une hauteur de terrain a partir d'un seed et d'un bruit de valeur entier lisse. Les calculs sont deterministes, independants de Unity, et les colonnes traversant une frontiere de chunk gardent la meme hauteur.
- Les identifiants generes sont air `0`, pierre `1`, sol `2` et herbe `3`; les identifiants non definis restent utilisables pour les tests d'edition.
- Le monde retourne l'air pour les cellules hors limites et refuse les editions hors du monde. Les edits sont stockes comme differences par rapport au terrain genere; remettre un bloc a sa valeur d'origine retire l'edit du snapshot.
- Les operations `TryGetBlock` et `TrySetBlock` refusent les coordonnees hors limites sans modifier l'etat.
- `CopyBlockData` rend une copie defensive de l'etat.
- `ComputeStableHash` calcule un hash FNV-1a 64 bits sur les coordonnees du chunk (octets little-endian), puis les blocs dans l'ordre canonique. Il sert a comparer des etats deterministes; ce n'est pas un hash cryptographique ni un format de sauvegarde versionne.
- Le maillage genere une face pour chaque voisin absent ou air et supprime les faces internes entre deux blocs solides, y compris les faces entre chunks adjacents. Une edition sur une frontiere reconstruit uniquement le chunk et son voisin immediat affectes. Chaque face reste independante; il n'y a pas de maillage greedy.
- Le materiau URP `Assets/Materials/VoxelPrototype.mat` peut etre recolore a l'execution sans modifier l'asset partage.
- `TechnicalPreview` genere un terrain borne de 4 x 1 x 4 chunks avec un seed fixe et cree un collider de maillage par chunk.

Exemple:

```csharp
var chunk = new VoxelChunk(0, 0, 0);
chunk.TrySetBlock(3, 4, 5, 1);
chunk.TryGetBlock(3, 4, 5, out var blockId);
```

Le modele et le codec de snapshot ne referencent pas Unity et n'effectuent pas d'E/S disque. La couche Unity ecrit les snapshots localement sous `Application.persistentDataPath`; F5 sauvegarde et F9 charge. Le fichier contient une signature, une version, le seed, les dimensions, les differences et un checksum FNV-1a 64 bits (non cryptographique). Un fichier invalide ou incompatible est refuse sans appliquer ses edits. Rien n'est envoye sur le reseau.

Le joueur utilise un `CharacterController` contre les colliders de maillage; WASD ou ZQSD selon le choix du menu pause deplace le joueur, la souris regarde, Espace saute et Shift accelere. Le clic gauche pose un bloc adjacent a la face visee (y compris de l'autre cote d'une frontiere de chunk); le clic droit supprime le bloc vise. R recolore les materiaux locaux. Echap ouvre les reglages clavier persistants. Dans la zone d'usine guidee, B bascule les modes, 1/2 choisissent convoyeur/machine, T tourne, F pose et X retire l'element vise; une ligne correctement orientee permet de recolter le minerai et de recuperer la piece avec E. La recette et le transport sont simules par `MekaSim.FactorySystem`, independamment du monde voxel.

## Mesures reproductibles

F8 lance un echauffement puis cinq repetitions avec le seed et les dimensions de la scene. Le journal Unity rapporte le nombre de chunks, faces exposees, triangles et les medianes des temps de generation et de maillage. Ces temps dependent du materiel et de la charge; comparer les memes parametres sur la meme machine, en build Windows, et ne pas les traiter comme une promesse de FPS.

Le HUD affiche egalement FPS instantanes, temps de frame et memoire allouee. Les tests EditMode verifient determinisme, coherence des frontieres, stockage, limites, hash, meshing inter-chunks, collision du joueur, round-trip du snapshot, refus du checksum invalide et coherence des comptes du benchmark.

## Hors perimetre

Pas de streaming ou monde infini, de maillage greedy, registre de blocs, compression ou replication reseau. La construction reste une ligne guidee de quatre convoyeurs et d'une machine; elle n'est pas un systeme generique de construction ni de progression, mekas ou agriculture. L'edition reste locale, sans autorite serveur ni editeur integre; le chisel 16x16x16 n'est pas le modele du monde.
