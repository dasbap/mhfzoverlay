# Catalogue d'armures Rain

Le catalogue embarque les noms des armures indexees par les tables natives de Rain. L'overlay ne lit pas le fichier du jeu au lancement : il utilise la ressource compressee `Catalog/RainGearNames.json.gz`.

## Correspondance des identifiants

Les identifiants memoire d'armure sont des index de table. Le prefixe identifie l'emplacement :

| Prefixe | Table |
| --- | --- |
| `h` | Tete |
| `b` | Torse |
| `a` | Bras |
| `w` | Taille |
| `l` | Jambes |

Un meme ID numerique peut designer deux pieces differentes selon l'emplacement. Exemple : `h3527` est Goruganosu Head Z, tandis que `w3527` est Manteau Alisha ZP.

## Resolution des noms

Ordre de resolution :

1. Traduction francaise communautaire.
2. Nom anglais Ferias, lorsque la traduction francaise manque.
3. Traduction anglaise communautaire.
4. Nom japonais extrait de Rain, conserve uniquement pour les entrees sans traduction latine utilisable.

Les armes, decorations, talents et objets continuent d'utiliser leurs catalogues existants. Le nouveau catalogue cible les cinq emplacements d'armure.

## Lecture de l'equipement du groupe

Rain expose quatre acteurs natifs. L'overlay lit chaque bloc d'equipement a l'offset acteur + `0x3A0`, avec un pas d'acteur de `0x1050`. Chaque lecture est encadree par des verifications de l'en-tete, du nom et du bloc d'equipement. Seuls les acteurs identifies comme humains sont presentes.

Cette lecture couvre les quatre emplacements natifs du groupe, pas les 54 entrees du lobby. La table de lobby et les blocs d'equipement des joueurs hors de ces quatre acteurs ne sont pas encore valides et ne sont donc pas lus.

## Sources

- Donnees Rain Frontier locales : `Client/dat/mhfdat.bin`, SHA-256 `DD2E0225488841C60C768D03752401E69637058AEB5C6A160F5B841CB94E098D`.
- Extraction des tables : [FrontierTextHandler](https://github.com/Houmgaor/FrontierTextHandler), revision `ed855dc7e4fbe5abecbe16b6491e1beca0643284`.
- Traductions : [MHFrontier-Translation](https://github.com/Mogapedia/MHFrontier-Translation), release `v0.3.0`, revision `3b20de8af75cb3e9cd941a2d0e101930a0672c58`. Licence GPL-3.0, copie jointe dans `licenses/MHFrontier-Translation-GPL-3.0.txt`.
- Catalogue Ferias deja integre : revision source `b7911a0f8c87891f7196ef8c394e182f062e9d57`.

Les noms japonais sont des chaines extraites du fichier du jeu. Le fichier embarque ne conserve ces chaines qu'en solution de repli, lorsque les deux jeux de traductions ne fournissent pas de nom utilisable.

## Regenerer la ressource

Prerequis : Python 3.11+, une copie de FrontierTextHandler, le fichier Rain `mhfdat.bin`, et les deux archives de traduction `translations-fr.json.gz` et `translations-en.json.gz` de la release `v0.3.0`.

Depuis le dossier FrontierTextHandler, extraire les cinq sections :

```powershell
py -3 main.py data\mhfdat.bin output\dat-armors-head.csv --xpath=dat/armors/head
py -3 main.py data\mhfdat.bin output\dat-armors-body.csv --xpath=dat/armors/body
py -3 main.py data\mhfdat.bin output\dat-armors-arms.csv --xpath=dat/armors/arms
py -3 main.py data\mhfdat.bin output\dat-armors-waist.csv --xpath=dat/armors/waist
py -3 main.py data\mhfdat.bin output\dat-armors-legs.csv --xpath=dat/armors/legs
```

Placer les cinq JSON extraits et les deux archives de traduction dans un dossier, puis lancer depuis la racine du depot :

```powershell
py -3 tools\RainGearCatalogImport\Import-RainGearCatalog.py --extracted <dossier-extraction> --french <translations-fr.json.gz> --english <translations-en.json.gz> --output src\RainOverlay.Core\Catalog\RainGearNames.json.gz
```

Le catalogue genere est embarque au build. Aucun acces reseau ni chemin du client Rain n'est requis a l'execution.
