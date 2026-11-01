# Versions locales et retour aux sources

Les builds sont conservées sous `artifacts/versions/<version>/win-x86/`.
Les résultats des premiers contrôles sont consignés dans
[le rapport de vérification](versioning-verification.fr.md).
L'exécutable garde le nom `RainOverlay.exe` ; le dossier identifie la version.
Ce nom n'est pas une correction des incompatibilités Rain.

Chaque nouvelle build contient :

- `RainOverlay.exe`, avec la version et le commit embarqués ; la version est
  aussi visible dans le menu de configuration et l'infobulle de notification.
- `build.json` : version, commit complet, état propre ou modifié, SDK, date UTC,
  résultats des tests, taille et empreinte SHA-256 de l'exécutable.
- `sources.zip` : les sources du dépôt utilisées, sans `.git`, outils ni anciens
  binaires ; son empreinte et celle de l'inventaire source sont dans le manifeste.
- `tests/memory-tests.trx`, README et licences.

Le script refuse d'écraser un dossier existant, même explicitement demandé avec
`-Output`. Il construit d'abord dans `.tools/build-staging`, audite le résultat,
vérifie que les sources n'ont pas changé pendant la compilation puis déplace le
dossier complet dans l'archive. Un échec conserve les anciennes versions intactes.

## Préparer la version suivante

1. Modifier les sources et utiliser `scripts/Bump-Version.ps1` pour incrémenter
   le patch (par défaut), ou `-Part minor` / `-Part major`. Ce script synchronise
   le projet et le manifeste Windows.
2. Faire un commit local des changements.
3. Exécuter `scripts/Build.ps1 -Dotnet .\.tools\sdk10\dotnet.exe`.
   Le dossier de destination est déterminé par la version du projet.
4. Une fois les vérifications réussies, créer un tag local `v<version>` sur le
   commit utilisé. Les tags ne sont jamais poussés automatiquement.

Une build ordinaire exige un dépôt propre. `-AllowDirty` autorise explicitement
une build de développement, marquée `.dirty`, avec sa propre archive des sources.
La même version ne peut toujours pas être réutilisée : incrémenter avant une
nouvelle build. Pour les versions de développement modifiées, le ZIP fait foi,
et non le commit seul. Aucun lancement de jeu ou d'overlay dans ces scripts.

`scripts/List-Versions.ps1 -Verify` liste les versions et contrôle les empreintes
des exécutables et des archives source disponibles.

## Historique conservé

| Version | Fonction principale | Repère Git local des sources stabilisées |
| --- | --- | --- |
| 0.1.0 | PV, groupe, suivi prudent des dégâts | `v0.1.0` |
| 0.1.1 | HUD, graphique DPS et menu séparé | `v0.1.1` |
| 0.1.2 | Dégâts flottants discrets | `v0.1.2` |
| 0.1.3 | Archives immuables et traçabilité des builds | `v0.1.3` |
| 0.1.4 | Correction du démarrage WPF et diagnostic des exceptions | `v0.1.4` |
| 0.1.5 | Contrastes du menu, du HUD et des contrôles | `v0.1.5` |
| 0.1.6 | Déplacement des PV, préférences durables et menu entièrement masqué | `v0.1.6` |
| 0.1.7 | HUD de combat compact et suppression des panneaux vides | `v0.1.7` |
| 0.1.8 | Noms des monstres issus du catalogue de l'ancien overlay | `v0.1.8` |
| 0.1.9 | Défenses élémentaires dans l'onglet Groupe du menu | `v0.1.9` |

Les trois anciennes builds ont été copiées, sans modification, depuis
`artifacts/win-x86`, `artifacts/win-x86-ui` et `artifacts/win-x86-floating`.
Les dossiers d'origine sont conservés. Pour ces imports, `build.json` contient
la révision réellement embarquée mais laisse `Commit`, `Dirty` et `SourceSnapshot`
inconnus : leurs exécutables ont été compilés alors que des modifications locales
étaient encore présentes. Le commit embarqué seul ne prouve pas l'état exact
des sources. Les tags anciens sont des repères de code stabilisé, sans prétendre
reconstituer à l'octet près ces anciennes builds.

Pour travailler depuis une ancienne version, créer une branche depuis son tag,
par exemple `git switch -c retro/0.1.2 v0.1.2`. Pour retrouver précisément une
nouvelle build archivée, consulter son manifeste et son ZIP. Revenir à un ancien
exécutable ne restaure pas les paramètres utilisateur ; aucun de ces scripts
ne lit ni ne modifie les fichiers de `%LOCALAPPDATA%\RainOverlay`.

La compatibilité permanente Rain reste non validée. Les archives sont locales,
ignorées par Git ; elles ne sont ni installées ni publiées automatiquement.
