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
