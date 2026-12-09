# Architecture initiale

Les assemblies `VoxelSystem`, `FactorySystem` et `MekaSystem` peuvent dependre de `Common` et `GameState`, mais pas les unes des autres. `MekaSim.Architecture.Tests` verrouille cette separation.

`SimulationTick` fournit une valeur de tick stable et `ISimulationSystem` definit uniquement un point d'entree deterministe. `Network.Contracts` expose seulement un contrat de commandes datees et une entree autoritaire abstraite. Le monde voxel a une sauvegarde locale versionnee, mais il n'y a pas de format de replication authoritative, de synchronisation, de transport reseau ou de serveur.

Le projet ne modelise pas le monde autour de voxels detailles. Le chisel 16x16x16 est reserve aux elements techniques importants, a l'outillage, a certaines decorations et aux details fins. La progression vise les chaines de production et l'interdependance des recettes.
