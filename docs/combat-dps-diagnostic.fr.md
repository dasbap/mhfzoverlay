# Diagnostic DPS du 1er novembre 2026

L'utilisateur a signalé le début du combat. Deux relevés successifs bornés
à 30 secondes ont été effectués en lecture seule, après reconnaissance du
moteur par les signatures exactes. Le jeu et l'overlay 0.1.9 déjà ouverts
n'ont pas été relancés ou modifiés. Aucun refus de protection n'a été observé
pendant ces relevés ; cela ne valide pas l'acceptation permanente par Rain.

Les journaux restent sous `%LOCALAPPDATA%\RainOverlay\diagnostics`, fichiers
`combat-20261101-195106-ddb2dc5df8ec4af7b27bf4af4e8895b4.jsonl` et
`combat-20261101-195201-f21270bbe3854e04bb08896b4a123ee5.jsonl`.
Les données brutes et noms de groupe ne sont pas ajoutés à Git.

## Résultats du collecteur 0.1.9

Chaque relevé contient 479 instantanés, avec son historique indépendant.
Ce ne sont pas les totaux complets de quête ni ceux de l'instance d'overlay.

| Dernier instantané | Total comptabilisé | Attribué | Non attribué |
| --- | ---: | ---: | ---: |
| Premier relevé | 76 | 27 | 49 |
| Second relevé | 901 | 455 | 446 |

Au dernier instantané du second relevé, les 455 dégâts attribués se
répartissent entre deux compagnons : 93 et 362. Le joueur et le troisième
compagnon n'ont pas de part attribuée. Cela ne signifie pas qu'ils n'ont
infligé aucun dégât. Le monstre observé a l'ID 21.

## Réinitialisation de l'historique confirmée

À 7 122 ms du second relevé, le total est 93. À 7 184 ms, un compagnon
n'apparaît plus dans Party ; à 7 247 ms, la même identité revient. Le moteur
reste reconnu et le statut reste celui de lecture normale. À 7 309 ms, le
total repart à zéro avec les mêmes PV 19 865. Le changement transitoire de
la clé de groupe dans Telemetry appelle Clear et efface l'historique.

La baisse de PV entre la première valeur confirmée (19 958) et la dernière
(18 964) vaut 994. Le total final 901 ne contient plus les 93 précédant cette
réinitialisation. Le relevé confirme donc à la fois des pertes non attribuées
et une perte d'historique, deux phénomènes distincts.

## Attribution restant à améliorer

Les intervalles observés sont généralement autour de 62–65 ms. Le tracker
exige un changement de compteur récent (60 ms) pour attribuer une perte.
Par exemple, un indice de compteur est présent à 9 069 ms ; la baisse de PV
suivante est visible dans Evidence à 9 133 ms. Une fenêtre de 60 ms peut
expirer entre deux lectures. Les champs Evidence sont lus après Snapshot :
ils ne prouvent pas la cause exacte de chaque rejet ni l'auteur de chaque
coup. D'autres pertes présentent une source absente ou un compteur inchangé.

La fenêtre n'est pas élargie arbitrairement : cela pourrait attribuer un
coup à un ancien descripteur. Une correction complète nécessite de conserver
des observations plus fines, puis de tester les règles sur ces traces,
notamment pour les coups simultanés, effets différés et compteurs saturés.

## Correction conservatrice préparée pour 0.1.10

Une lecture de membre absente masque ses données courantes et invalide les
baselines à l'entrée et à la sortie de cette incertitude. Les totaux déjà
confirmés sont conservés si la même identité revient. Ils ne sont jamais
utilisés pour attribuer de nouveaux coups à un membre illisible. Un membre
nouveau/remplacé ou un changement de contexte invalide toujours l'historique.
Les identités mémorisées servent uniquement à distinguer remplacement et
indisponibilité ; elles ne sont pas réaffichées en l'absence de lecture.

Deux tests simulés reproduisent l'indisponibilité d'un membre puis son
retour, et son remplacement après une lecture manquée. Ils vérifient aussi
que les pertes à travers le trou de lecture ne sont pas reconstruites.
Les données inconnues restent non attribuées. Aucun nouveau relevé en direct
n'a été effectué avec la correction ; elle ne corrige pas encore toutes les
attributions. Les PV des parties et l'équipement des alliés restent à valider.

## Vérification et archive

`scripts/Build.ps1` a validé 162 tests simulés, 14 contrôles de versionnement
et l'audit statique, puis compilé sans avertissement la version autonome
Windows x86 0.1.10 depuis le commit propre `7ad9364`.
Archive immuable : `artifacts/versions/0.1.10/win-x86`.
SHA-256 de l'exécutable :
`2C855184F3256F3788B4DE0870CA8C2BE330BF07DCACE07C2E027991A4A546BC`.
Les sources exactes, résultats de tests et manifestes accompagnent le binaire.
La sonde a été compilée séparément, sans avertissement, avant les relevés.
Aucun lancement de cette nouvelle version, push ou publication.
