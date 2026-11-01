# Affichage des parties — 0.1.12

Après les relevés de corrélation, l'utilisateur a confirmé les noms à
réutiliser depuis l'ancien overlay. Cette confirmation n'est pas présentée
comme une vérification anatomique indépendante pour toutes les espèces.

## Origine des noms

L'ancien `AddressModel.FindPartName` consulte `EZlion.Mapper.MonsterPart.IDName`.
La dépendance locale est EZlion **8.0.0**, licence MIT, copyright Doriel
Rivalet 2024, commit de provenance indiqué dans son nuspec :
`e346f6d2dc98d814eef38d9cb5b2c6c9b2361423`.

La propriété statique de cette DLL locale a été exportée sans lancer le jeu
ou l'overlay, ni importer de données utilisateur. Les 46 groupes et leur
ordre sont conservés dans `Catalog/LegacyMonsterParts.json`, embarqué dans
Core. La dépendance EZlion entière n'est pas ajoutée à l'application.

SHA-256 de la DLL d'origine :
`5AC0024E387ECF73FBED6DEF5E6A6710E99AC5E725DB4BF338F154AA3BB0868D`.
SHA-256 du JSON exporté :
`AE8B429F5D1AC68B2C641613CCB49BF28DF7CEFFB67FF421BECBA6AA7A6002E4`.
La notice de copyright est conservée dans LICENSE.md.

Pour le Plesioth (ID 21), l'ordre des indices de recherche 1 à 10 est :

| Indice | Nom d'origine | Nom affiché |
| --- | --- | --- |
| 1 | Body | Corps |
| 2 | L. Fin | Nageoire G |
| 3 | R. Fin | Nageoire D |
| 4 | L. Leg | Patte G |
| 5 | R. Leg | Patte D |
| 6 | Neck | Cou |
| 7 | Head | Tête |
| 8 | Tail | Queue |
| 9 | Tail Tip | Bout de queue |
| 10 | None | Masqué |

Le premier compteur n'est donc pas la tête. Les compagnons et les impacts
réels n'étaient pas isolés pendant les relevés : viser la tête ne permettait
pas de renommer le premier compteur à partir de sa seule variation.
Les entrées `None`, `?`, les espèces inconnues et indices invalides ne
produisent aucun nom de remplacement.

## Affichage et limites

Seul le **Plesioth ID 21**, testé dynamiquement sur Rain, alimente ce nouvel
affichage. Les autres espèces restent masquées même si leur nom de partie
existe dans le catalogue. Les variantes et changements de disposition ne
sont pas supposés compatibles à partir de la seule table des noms.

Les valeurs actuelles sont présentées en deux colonnes sous les PV globaux,
dans le même widget déplaçable. Le menu Affichage contient une option dédiée,
activée par défaut et persistée dans les paramètres de RainOverlay. Le menu
reste une interface de contrôle. Une indisponibilité retire les lignes ;
elles ne sont pas conservées d'un instantané à l'autre.

Aucun maximum, pourcentage, progression normalisée ou état de casse n'est
inventé. Zéro lisible reste zéro sans signifier « cassé ». `65535` est exclu
des valeurs affichées, et le compteur sans nom est masqué. Les valeurs peuvent
se réinitialiser ou augmenter après un seuil ; les PV des parties ne doivent
pas être additionnés aux PV globaux ni utilisés pour attribuer des dégâts.

Le lecteur vérifie les signatures avant ses lectures de gameplay, rejette
les pointeurs invalides, lectures partielles, changements d'entité/en-tête,
blocs incohérents et changements de contexte. Son résultat doit correspondre
à l'espèce et à l'entité de l'instantané. Les PV globaux de sa lecture doivent
être disponibles. Les chargements et changements de zone continuent
d'invalider l'instantané global. Le lecteur de diagnostic et le HUD utilisent
désormais le même code de lecture, sans multiplier les implémentations.

Les tests couvrent l'ordre exact du Plesioth, tête au septième emplacement,
absence de noms inventés, sentinelles, zéro, absence de PV globaux, espèce
non testée et remplacement d'entité, en plus des neuf tests du lecteur.
La compilation vérifie le XAML ; la nouvelle interface n'est pas lancée
automatiquement et reste à vérifier visuellement sur demande explicite.

L'archive 0.1.12 a été compilée depuis le commit propre `8e9ca32`, avec
180 tests simulés réussis, 14 contrôles de versionnement et audit statique
validés. SHA-256 de l'exécutable :
`600E90B1CC898327ADC78BBDE9A28E30BEEA4DFCCC0D578B5EFC1A2A38016B1C`.
Elle n'a pas été lancée. La demande suivante d'étendre à tous les monstres
est traitée dans `compact-monster-parts.fr.md` ; cette archive reste inchangée.
