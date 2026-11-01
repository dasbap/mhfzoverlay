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
