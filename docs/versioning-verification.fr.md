# Vérification du versionnement — 1er novembre 2026

La version **0.1.3** a été compilée et auditée depuis le commit propre
`da406db442af57fa80ea6e078bef32fc3510c146`, sans lancement de jeu, d'overlay ni
de sonde mémoire réelle. Aucun push ni publication.

## Vérifications réussies

- **98 tests simulés réussis**, aucun échec ni test ignoré.
- **14 contrôles de versionnement** : incréments patch/minor/major, refus de
  versions invalides, protection des chemins, déplacement validé du dossier
  de préparation, refus d'écrasement, conservation des fichiers existants,
  JSON valide, ZIP de sources et exclusion de `.git`, `.tools`, `artifacts`.
- Compilation Windows x86 autonome, SDK 10.0.403, audit statique réussi.
- Identité embarquée vérifiée par lecture des ressources PE, sans exécution :
  `0.1.3+da406db442af57fa80ea6e078bef32fc3510c146`.
- Manifeste `build.json` : `Dirty: false`, 98 tests réussis, empreintes des sources,
  de leur archive et de l'exécutable.
- `List-Versions.ps1 -Verify` : empreintes des quatre exécutables et de l'archive
  des sources de 0.1.3 validées.
- Nouvelle invocation de Build sur 0.1.3 volontairement tentée : rejet immédiat
  « Version already exists », sans compilation ni modification du binaire.
- Import des anciennes versions relancé : aucune copie écrasée.
- Tags locaux créés : `v0.1.0`, `v0.1.1`, `v0.1.2`, `v0.1.3`.

## Archive 0.1.3

`artifacts/versions/0.1.3/win-x86/`

| Fichier | SHA-256 |
| --- | --- |
| RainOverlay.exe | `DCC4953CD65E5C89C8FFD3839D8E185EA924D235B92A6670DC363F7F1305AD3E` |
| sources.zip | `75A3AD6993335E2B5F48EB169B35E4381111D4D1740CEA796B74A18EAFBF68FB` |

Le rapport TRX est inclus dans `tests/memory-tests.trx`. L'archive est laissée
inchangée après sa création ; ce rapport ultérieur est conservé dans le dépôt.

## Limites

Les sources exactes des anciens exécutables ne sont pas garanties par leur
commit embarqué ; les imports le déclarent explicitement. Leurs tags désignent
des sources stabilisées, comme expliqué dans [versioning.fr.md](versioning.fr.md).
L'archive 0.1.3 contient les sources et la documentation présentes au moment
de sa compilation ; les rapports de vérification ajoutés ensuite n'y sont pas.

Les dossiers d'origine, le projet historique et les paramètres utilisateur
restent conservés. Les scripts n'effectuent aucune migration ou restauration
de paramètres. Aucun test visuel ou en jeu : la compatibilité permanente Rain
reste non validée, notamment vis-à-vis des refus 048-119 et 012-22 déjà signalés.
