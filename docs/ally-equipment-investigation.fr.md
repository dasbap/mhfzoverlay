# Équipement des alliés — état de la recherche

Demande : consulter les armes et pièces d'armure des alliés dans le menu
Groupe, sans ajouter d'informations au HUD de combat. Fonctionnalité non
implémentée : aucune source d'équipement par allié n'est actuellement validée.

## Ce que fournit l'ancien projet

Dans `MHFZ_Overlay/Models/Addresses/AddressModelHGE.cs`, les accesseurs
`BlademasterWeaponID`, `GunnerWeaponID` et `Armor*ID` lisent des adresses
fixes relatives à `mhfo-hd.dll`. Ils ne prennent pas d'indice de membre :

| Champ | Offset HGE historique |
| --- | --- |
| Arme | `0xDC6BB52` |
| Tête | `0xDC6BB12` |
| Torse | `0xDC6BB22` |
| Bras | `0xDC6BB32` |
| Taille | `0xDC6BB42` |
| Jambes | `0xDC6BAF2` |

Les accesseurs de décorations associés sont également fixes. Les propriétés
de noms dans `ViewModels/Windows/AddressModel.cs` utilisent ces accesseurs.
Les méthodes `GetArmor*NameForRunID` et la lecture `GetPlayerGear(runID)`
concernent des équipements enregistrés dans la base de l'ancien projet,
pas une lecture en temps réel de chaque allié. Cette base n'est pas importée.

Ces offsets historiques ne constituent pas une validation Rain, même pour
le joueur local. Le pas `0x1050` du lecteur de groupe ne suffit pas à prouver
que les équipements des autres acteurs ont le même format ou les mêmes IDs.
Une lecture stable et un ID plausible ne prouvent pas l'identité d'une pièce.

## Conditions restantes

Avant de brancher cet affichage, il faut établir une source Rain par membre,
son association à l'identité du membre et le catalogue correspondant (armes
de mêlée/distance, armures et éventuelles variantes). La validation doit
distinguer les équipements réels des apparences et ne pas attribuer aux
compagnons la structure d'équipement des joueurs sans preuve.

Le futur affichage restera dans Groupe. Chaque pièce non identifiée sera
masquée ; les données seront effacées avec les instantanés invalidés. Aucun
équipement ne sera reconstruit à partir des résistances ou de l'apparence.

Investigation uniquement statique. Aucun lancement du jeu, de l'overlay ou
d'une sonde ; aucun nouvel accès mémoire ; aucun changement du projet
original. Pas de nouvelle build pour ce document : la version disponible
reste 0.1.9, avec les défenses élémentaires dans Groupe. La demande
d'équipement des alliés reste ouverte et nécessite une validation dédiée,
qui ne sera pas lancée sans demande explicite de l'utilisateur.
