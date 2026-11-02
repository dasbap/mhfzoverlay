# Comparaisons et matériaux Ferias — 0.1.17

Le menu comprend un onglet Améliorations distinct des valeurs réellement lues.
Il permet de sélectionner une ou plusieurs pièces équipées, un niveau de départ
de référence et une destination dans la même famille, y compris un niveau ou
rang inférieur. Les boutons moins/plus règlent le niveau ; Étape suivante utilise
les liens de progression explicites. Plusieurs branches imposent un choix dans
la liste. Aucun changement de niveau ou d'équipement n'est appliqué au jeu.

Une correspondance de référence exige l'emplacement, l'identifiant et le nom
normalisé exact ; aucune similarité approximative. L'alias Anol Lance/Anoru Lance
et la ponctuation guillemets/crochets couvrent le cas déjà confirmé en jeu.
Les cinq pièces d'armure et la lance du dernier relevé possèdent une référence.
Les cuffs ne sont pas présentés comme des armures améliorables.

## Niveaux et coûts

Un niveau G lu et compatible peut servir de départ. Les niveaux d'armure ne sont
toujours pas lus : un niveau de départ doit être sélectionné dans la référence.
Quand Ferias ne définit qu'un niveau pour ce rang, ce niveau unique de référence
est présélectionné ; le niveau porté reste explicitement non lu. Aucun maximum
ni niveau d'armure Rain n'est déduit de cette sélection.

Le parcours suit les niveaux successifs et les parents explicitement requis.
Il additionne chaque recette intermédiaire connue. Les noms ou identifiants
voisins ne créent jamais une branche. Le trajet retenu minimise le nombre
d'étapes ; aucune optimisation de prix n'est prétendue. Plusieurs trajets les
plus courts rendent le coût indisponible. Une comparaison vers le bas ne génère
aucun remboursement. Les transformations non documentées restent indisponibles.

Les pièces cochées partagent une liste totale de matériaux. Une recette
manquante, un trajet ambigu ou une comparaison seule empêche un faux total
complet ; la liste ne saute pas discrètement la pièce inconnue. Aucun décompte
d'inventaire ni soustraction des matériaux possédés. Aucun nombre d'échecs ou
succès d'amélioration n'est estimé. Les montants en z/Gz ne sont pas agrégés,
faute d'unité validée pour chaque étape. Les recettes alternatives ambiguës et
les jetons non compris sont rejetés à l'import, sans recette vide de remplacement.

Exemple Ferias contrôlé contre la fiche source :
Anoru Lance Wunsch (3412A) vers Sharp (3412B) : 3A76 ×5, 3A71 ×1, 3A6E ×2.
Hyujikiki ZF Helm (h2E93) possède un niveau de référence ; ZY Helm (h2E94), sept.
Le passage ZF vers ZY niveau 1 exige 37BB ×20, 37BD ×3, 37C7 ×1, 37C3 ×5.
Les données Rain peuvent différer : l'attaque native de la lance relevée était
1423, alors que cette référence donne 1193. Les valeurs Ferias ne remplacent
jamais la fiche lue et ne sont pas annoncées comme des coûts Rain validés.

## Catalogue hors ligne

Source demandée : [Ferias English](https://xl3lackout.github.io/MHFZ-Ferias-English-Project/),
commit b7911a0f8c87891f7196ef8c394e182f062e9d57.
L'importeur tools/FeriasImport lit uniquement des littéraux JSON extraits des
tables statiques ; il n'exécute aucun JavaScript et n'accède à aucun processus.
Les fichiers attendus et leurs SHA256 sont fixés dans ExpectedSources.json.
Toute source différente est refusée. Le fichier de sortie est créé sans écrasement.

Commande de reproduction, après téléchargement des fichiers épinglés dans un
cache de travail : dotnet run --project tools/FeriasImport -- <cache> <nouveau.bin>.
Les 17 sources nécessaires sont skill/equip.js, damage/equip.js,
sozai/buki_sozai.js et les 14 pages buki/<classe>.htm. Le cache n'est pas inclus
ni chargé par l'application. L'import ne lit/modifie aucun fichier du jeu.

Le catalogue embarqué contient 77645 références dans 19950 familles, sur
10319942 octets. La plus grande famille a 48 entrées et 98 niveaux. Un index
permet de décompresser seulement les familles consultées, avec un cache de huit
familles. L'application n'effectue aucun téléchargement et n'embarque aucun
navigateur. Les niveaux G50 documentés sont consultables ; les armes à paramètres
aléatoires, Tour et évolution F/Q non modélisées sont exclues. Les branches des
pages G/SP non importées ne sont pas inventées.

Deux exports indépendants ont produit le SHA256 du catalogue :
8D2938A486670C20B43F66D406EBB9CE23195AAD1DC0ACF0776BE78E2C95DDB9.

## Icônes et persistance

Icônes Ferias : jambes tile074 (lien utilisateur), tête tile076, torse tile077
(lien utilisateur), bras tile078, taille tile079. PNG inspectés localement.
Les icônes de la fiche réellement portée restent neutres sans rareté Rain lue.
Dans la comparaison, les couleurs suivent la rareté de référence de la pièce
sélectionnée, avec mention Ferias ; aucune couleur par catégorie inventée.
Les contours noirs sont conservés dans le rendu. Les symboles Z restent issus
d'un token exact du nom connu. Voir THIRD_PARTY_NOTICES.md pour les attributions.

Les comparaisons sont enregistrées à chaque modification sous
%LOCALAPPDATA%/RainOverlay/upgrade-plan-v1.json, avec remplacement atomique et
sauvegarde .bak. Les champs inconnus sont conservés. Les autres versions peuvent
ignorer ce fichier sans l'altérer. Aucun import des paramètres de l'ancien projet.
Un équipement devenu indisponible efface les lignes et totaux visibles ; les
préférences ne transforment jamais une valeur choisie en valeur mémoire.

## Critiques et vérifications en jeu

La référence expose seulement l'affinité de base de l'arme, nommée Affinité arme
Ferias. Elle ne constitue pas le taux critique du build. Aucun total n'est
reconstitué depuis les talents, sigils, tranchant ou bonus conditionnels.
Le multiplicateur critique du build Rain n'est pas validé ; aucun x1,25 par
défaut n'est affiché. Les coups critiques/dégâts absolus ne sont pas inventés.

L'utilisateur a confirmé 153 comme affinité affichée. Il ne s'agit pas d'un
lecteur validé, ni d'une probabilité de critique 153 % codée en dur.
Le mode diagnostic borné --critical-once a été préparé pour comparer un petit
voisinage statistique stable après signatures, équipement et contexte vérifiés.
Lors de la tentative autorisée du 2 novembre 2026, aucun client n'était présent :
arrêt avant ouverture mémoire/lecture du moteur. Aucun redémarrage ni relance.
La validation nécessite encore de confronter plusieurs valeurs natives aux
valeurs affichées et d'identifier les effets conditionnels propres à Rain.

Le nouveau menu n'a pas été lancé. Les contrôles interactifs et le rendu restent
à vérifier sur une demande explicite. Aucun test de compatibilité permanente
Rain ne découle de la compilation ni des références Ferias.
