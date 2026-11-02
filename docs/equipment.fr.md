# Équipement local — 0.1.15

La page Équipement du menu affiche l'arme, les cinq pièces d'armure, leurs
noms et décorations reconnus, les effets des sigils de l'arme et les cuffs.
L'acquisition est séparée du rendu, toutes les 500 ms seulement lorsque cette
page est visible. Fermer le menu ou changer d'onglet arrête ces lectures.
Une lecture manquante remplace l'ensemble précédent par une donnée indisponible.

Les offsets proviennent de AddressModelHGE.cs de l'ancien projet conservé intact.
Ils concernent le joueur natif 0 uniquement : un autre emplacement local est
refusé. Aucune extrapolation des équipements des alliés n'est faite.
Les signatures exactes sont vérifiées avant acquisition ; les lectures partielles,
pointeurs invalides et changements de contexte/bloc pendant l'acquisition sont
refusés. Les cuffs et sigils instables sont masqués indépendamment.

## Catalogues

LegacyGear.json.gz embarque uniquement les tables statiques EZlion 8.0.0 utilisées
par l'ancien projet : WeaponBlademaster, WeaponGunner, ArmorHead, ArmorChest,
ArmorArms, ArmorWaist, ArmorLegs, Item et SkillSigil. Aucun chargement de la DLL
EZlion dans l'application, aucun accès réseau. Licence MIT, Doriel Rivalet 2024,
notice conservée dans LICENSE.md. DLL source SHA256 :
5AC0024E387ECF73FBED6DEF5E6A6710E99AC5E725DB4BF338F154AA3BB0868D.
Les traductions restent celles de ce catalogue, parfois différentes de Rain
(Anol/Anoru, Anorupatisu/Anorupatiasu). Les entrées inconnues sont masquées.
Les catalogues de quêtes et talents ne sont pas nécessaires à cette page.

## Relevé explicitement autorisé le 2 novembre 2026

Deux acquisitions ponctuelles avec tools/RainCombatCheck --equipment-once,
aucun lancement du jeu ou de l'overlay, aucun journal mémoire enregistré.
Arme Anol Lance "Wunsch", tête et bras Hyujikiki ZF, torse Bogabado ZY,
taille Hyujikiki Z, jambes Anorupatisu ZY ; utilisateur ayant confirmé la
concordance des pièces et du sigil Lance Up +13 / T.Change(Lance) +1 /
T.Boost(Lance) +2. Le second relevé lit Wind Res Up SZ, correspondant au cuff
visible sur la capture fournie. Décorations reconnues dans chaque pièce.

## Limites

Le niveau G de l'arme reprend le champ dédié de l'ancien lecteur, uniquement
pour une valeur reconnue de 1 à 100. Il était indisponible sur l'arme relevée.
Aucun niveau d'amélioration d'armure validé dans l'ancien lecteur : champ masqué.
Un identifiant Z/ZY/ZF dans le nom n'est pas un niveau d'amélioration inventé.
Les sigils sont présentés par enregistrement, sans affirmer une correspondance
avec un numéro de socket physique. Aucun sigil n'est attribué à l'armure.
Les talents actifs, les niveaux d'armure et l'équipement des alliés restent à
implémenter après validation de leurs propres structures.
La nouvelle interface n'a pas été lancée ; le relevé court ne prouve pas
l'acceptation d'un overlay permanent par la protection Rain.
