# Contribuer a MekaSim

Cette base est un prototype Unity/URP Windows. Les contributions doivent rester limitees au socle tant que les phases suivantes ne sont pas definies.

## Avant de contribuer

- Utiliser Unity 6.3 LTS (`6000.3.30f1`) et les packages deja declares dans `Packages/manifest.json`.
- Ne pas ajouter de dependance, asset tiers ou licence sans justification et verification.
- Garder le prototype voxel limite au chunk de base; ne pas commencer la chaine d'usine complete ni un transport reseau.
- Conserver les assemblies de domaines independantes; les dependances partagees passent par `Common` et `GameState`.
- Garder les `.meta`, les scenes et les parametres Unity versionnes. Les fichiers generees (`Library`, `Temp`, builds) ne sont pas des sources.

## Verification locale

Executer les tests EditMode dans Unity Test Runner avant de proposer un changement. Pour une modification de scene ou de parametres, ouvrir le projet avec la version Unity cible et verifier la scene technique.

## Licence et contributions

- Le code source actuel (runtime, outils et tests) est sous GPL-3.0-only, sauf notice de perimetre plus precise.
- Les creations graphiques et sonores originales sont sous CC-BY-SA-4.0; fournir les attributions requises et conserver cette licence pour les adaptations.
- Le futur code specifique au serveur multijoueur sera sous AGPL-3.0-only. Les contrats partages actuels restent sous la licence du code source.
- Ne pas inclure d'assets tiers sans verifier leurs conditions et ajouter les attributions ou notices necessaires. Le PDF de conception existant n'est pas couvert par les licences du projet.
- En soumettant du contenu, confirmer que vous avez le droit de le distribuer sous la licence applicable. Aucun transfert de copyright n'est demande par cette politique.
- Les identifiants SPDX et les liens vers les textes officiels sont dans `LICENSE`; les textes complets ne sont pas copies dans le depot.
