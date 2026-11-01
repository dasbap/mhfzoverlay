# PV des parties — exigence pour la prochaine version

Demande utilisateur : afficher les PV des parties des monstres en combat,
en complément des PV globaux. Fonctionnalité à réaliser et à valider sur
Rain ; elle n'est pas présente dans la version 0.1.9.

## Première recherche statique

L'ancien `Models/Addresses/AddressModelHGE.cs` contient dix accesseurs
`Monster1Part1` à `Monster1Part10`. Ils lisent des mots de deux octets via
`mhfo-hd.dll+0xE37DD38`, aux offsets `0x348` à `0x390`, par pas de huit.
Le fichier comporte explicitement `TODO monster parts max values`.
Les autres monstres utilisent des décalages supplémentaires codés en dur.
Ces chemins ne constituent pas un lecteur validé pour Rain et ne doivent
pas être branchés directement sur les instantanés de production.

`ViewModels/Windows/AddressModel.cs` associe les noms via `MonsterPart.IDName`
et applique des substitutions pour certains monstres/variantes. Cette table
doit être examinée indépendamment de ces substitutions avant réutilisation.

Le `RainTonfaBlastReader` contient une correspondance de neuf parties et
des compteurs liés aux explosions Tonfa. Ces compteurs ne sont pas des PV
de parties ; son `MaximumHealth` ne représente pas leurs PV maximums.

## Résultat attendu

- Petites lignes sous les PV du monstre, hors menu, dans le même widget
  déplaçable ; option dédiée dans le menu pour les masquer.
- Nom de la partie uniquement si la correspondance espèce/variante est
  établie. Aucun nom anatomique supposé à partir d'un indice.
- PV actuels uniquement lorsqu'ils sont validés. Maximum, barre normalisée
  et pourcentage uniquement si le maximum possède une source validée.
  Ne pas déduire ce maximum de la première ou de la plus grande mesure.
- Distinguer les seuils de flinch, de casse et de sectionnement si la source
  permet de les identifier. Un compteur à zéro ou réinitialisé ne prouve pas
  à lui seul qu'une partie est cassée.
- Données indisponibles masquées, sans réutilisation des valeurs de l'ancien
  monstre ; effacement à la fermeture du jeu, aux chargements, changements
  de zone et changements d'entité.

## Validation nécessaire

Confirmer le format Rain, le chemin par entité, les parties actives et la
signification des compteurs. Ajouter des tests sur mémoire simulée pour les
lectures partielles, pointeurs invalides, incohérences entre deux lectures,
changements d'entité et absence de maximum. Conserver la vérification des
signatures du moteur avant les nouvelles lectures de gameplay.

Aucune lecture en direct n'a été effectuée pour cette recherche. La demande
de contrôler le DPS au prochain combat reste distincte ; attendre le signal
utilisateur avant toute sonde. Aucun lancement automatique ni modification
du projet original. Ce document ne constitue pas une nouvelle version binaire.

## Premier essai en direct — 1er novembre 2026

Après demande explicite de tests et choix de la tête comme cible, la sonde
`RainCombatCheck --parts-30s` a enregistré un relevé de 30 secondes, fichier
`parts-20261101-200045-44b300b0786e403ea3b7652af9052861.jsonl`, sous
`%LOCALAPPDATA%\RainOverlay\diagnostics`. Aucun redémarrage de l'overlay
0.1.10, aucun accès en écriture au jeu. Le lecteur de recherche reste dans
le projet de diagnostic, séparé de la télémétrie affichée par l'overlay.

480 itérations, dont 444 candidats cohérents, ont identifié une entité active
d'espèce 21 (Plesioth). Les PV globaux lisibles sont restés à 30 000 ; les dix
mots historiques sont restés à `1000, 2000, 2000, 1000, 1000, 1200, 4000,
1000, 65535, 0`. Les autres relevés sont indisponibles, sans réemploi de
valeurs précédentes. Ces mots bruts, notamment zéro et 65535, ne sont pas
interprétés comme des PV ou comme un état de casse.

Ce relevé ne montre aucune variation avec laquelle corréler un impact sur
la tête. Il ne valide donc ni la signification des compteurs, ni les noms,
ni leurs maximums. La première valeur mesurée n'est pas traitée comme un
maximum. Une confirmation utilisateur sur les impacts et une comparaison
pendant des coups restent nécessaires avant l'affichage de PV de parties.

Le lecteur revalide les signatures, l'entité et son en-tête, compare le
contexte avant/après et exige deux lectures identiques du bloc complet.
Neuf tests simulés supplémentaires couvrent les refus et les valeurs brutes,
pour un total de 171 tests réussis. La sonde compile sans avertissement.

Le jalon de sources est archivé localement sous 0.1.11, depuis le commit
propre `36666b8`. `scripts/Build.ps1` a validé les 171 tests simulés,
14 contrôles de versionnement et l'audit statique, puis compilé l'application
Windows autonome sans avertissement. SHA-256 de l'exécutable :
`EBEF7FA9BF5B04D00F59CFDB8218BFD2698A25E56620E579B79B2E2CAA8E1660`.
Cette archive ne fournit pas encore d'affichage de PV des parties. Elle n'a
pas été lancée ; l'instance 0.1.10 déjà ouverte est conservée. Aucun push
ni publication. Le journal brut reste local et hors Git.

## Nouveau relevé avec variation observée

À la demande « re check », un relevé supplémentaire de 30 secondes a été
effectué sans changer la sonde ni l'overlay. Fichier local :
`parts-20261101-200639-3ee7ddafe67a40c182a72c6a4a754925.jsonl`.
479 itérations, 479 candidats cohérents pour le même Plesioth, emplacement
zéro, entité `259244592`.

À 27 558 ms, entre deux itérations espacées de 62 ms, les PV globaux passent
de 17 867 à 17 785. Le premier mot candidat passe simultanément de 1 011
à 929 : les deux baisses valent 82. Les neuf autres mots sont inchangés.
L'utilisateur avait indiqué viser la tête ; le journal ne prouve pas à lui
seul l'emplacement anatomique réellement touché ni l'auteur du coup.

C'est une première corrélation dynamique compatible avec un compteur de
partie. Ce n'est pas une validation de maximum, de casse, de sectionnement
ou de correspondance anatomique. Notamment, 1 011 est supérieur au 1 000
observé initialement : ces mesures ne doivent pas servir à reconstruire un
maximum à partir de la première valeur. Les compteurs peuvent avoir des
réinitialisations, des multiplicateurs ou une autre sémantique à confirmer.

Le dernier relevé de confirmation, limité à 30 secondes, est conservé dans
`parts-20261101-200738-04e9a7167fe545b3b16cdfe304757976.jsonl`.
Il contient 478 itérations et 478 candidats cohérents pour la même entité,
avec une baisse des PV globaux de 16 709 à 16 284 (425).

| Instant relatif | Baisse PV globaux | Compteur candidat modifié | Baisse du compteur |
| --- | ---: | --- | ---: |
| 1 790 ms | 17 | 3 | 17 |
| 2 729 ms | 35 | 3 | 35 |
| 2 853 ms | 5 | 3 | 5 |
| 4 928 ms | 98 | 7 | 147 |
| 5 554 ms | 17 | 1 | 17 |
| 5 617 ms | 10 | 1 | 10 |
| 18 728 ms | 78 | 1 | 78 |
| 21 986 ms | 81 | 7 | 122 |
| 23 300 ms | 84 | 1 | 84 |

Les numéros sont des indices de recherche de 1 à 10, sans nom anatomique
attribué. Les compteurs 1, 3 et 7 terminent respectivement à 341, 537 et
6 171. Aucun maximum ni état de casse n'est déduit. Les neuf événements
montrent des diminutions cohérentes avec les coups ; les écarts du compteur
7 excluent l'hypothèse d'un simple duplicata des dégâts globaux pour tous
les compteurs. Ils ne suffisent pas à établir une formule universelle.
Les attaques des compagnons et les impacts anatomiques ne sont pas isolés.

Cette confirmation utilise la sonde déjà compilée et testée ; aucune source
exécutable ni interface n'est modifiée par ces nouveaux relevés. La capture
est terminée, aucun autre relevé n'est lancé automatiquement. Le moteur est
resté reconnu ; aucune incompatibilité n'a été observée par la sonde pendant
ces deux captures. L'acceptation permanente par Rain reste non garantie.
