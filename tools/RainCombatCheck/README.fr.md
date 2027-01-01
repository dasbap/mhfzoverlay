# Diagnostic court du DPS

Outil distinct de l'overlay, utilisant les lecteurs de RainOverlay.Core.
Ne lancer que sur demande explicite de l'utilisateur :

```powershell
.\.tools\sdk10\dotnet.exe build tools\RainCombatCheck -c Release
.\.tools\sdk10\dotnet.exe tools\RainCombatCheck\bin\Release\net10.0\RainCombatCheck.dll --capture-30s
```

Sans cet argument exact, il affiche seulement l'aide. La capture dure au plus
30 secondes après la découverte du moteur. Elle refuse plusieurs clients,
les signatures inconnues et les accès refusés, sans tentative administrateur.
La fermeture du client ou une signature invalidée arrête la capture.

Les journaux sont créés sans écrasement dans
`%LOCALAPPDATA%\RainOverlay\diagnostics`. Aucun réseau. Ils contiennent les
noms de groupe et les données observées : ne pas les publier automatiquement.
L'outil ne lance pas le jeu ni l'overlay, et n'est pas démarré par ce dernier.

`Snapshot` correspond au collecteur réel (confirmation des PV, suivi des
dégâts, attribution prudente). `Evidence` est une lecture ultérieure des
indices de source et compteurs. Les deux ne sont pas atomiques : ne pas
traiter Evidence comme la preuve de l'auteur d'une perte du Snapshot.
Les valeurs de compteur ne sont pas des montants de dégâts validés.

Chaque lancement établit son propre historique partiel. Ses totaux ne sont
pas ceux d'un overlay connecté depuis le début de la quête. L'intervalle
demandé est désormais 10 ms pour le combat, 50 ms pour les parties. Les
lectures ne se chevauchent pas ; `At` permet de mesurer les intervalles réels.
Les captures anciennes étaient à 50 ms. Le relevé peut manquer des coups.
Le collecteur ne publie plus ses attributions candidates aux joueurs : les
montants correspondants restent non attribués, conformément à la consigne
sans estimation. Les effets collectifs confirmés ont un canal séparé.

## Recherche sur les parties

L'argument explicite `--parts-30s` active un relevé distinct de 30 secondes.
Les signatures sont vérifiées avant chaque candidat, le contexte de quête,
zone et Road est comparé avant/après, l'entité est retrouvée puis revalidée,
et deux lectures complètes du bloc doivent être identiques.

`Candidates` conserve quatre emplacements, avec `null` pour tout relevé
indisponible. Chaque candidat contient les dix mots bruts historiques à
`entity+0x348`, espacés de huit octets, ainsi que le bloc de 80 octets et les PV globaux
s'ils sont lisibles. Ce mode n'affiche rien sur le HUD et n'interprète pas
ces mots comme des PV de parties. Zéro et 65535 restent des valeurs brutes
de recherche : ils ne signifient ni partie cassée ni maximum connu.
Le texte de statut du journal rappelle cette absence de validation.

Les tests simulent signatures inconnues, contexte de ville, pointeurs nuls
ou invalides, lecture partielle, changement de zone, entité modifiée et
bloc changeant entre lectures. Le fichier du lecteur est partagé avec le
projet Core. À partir de 0.1.12, le même lecteur gardé alimente aussi le HUD
pour le Plesioth, avec les noms d'origine confirmés par l'utilisateur.
À sa demande, 0.1.13 étend l'affichage aux espèces ayant des parties nommées
dans ce catalogue (139 identifiants). Seul le Plesioth a fait l'objet des
relevés en direct documentés. Le mode de diagnostic continue de conserver
les données brutes séparément, sans prétendre valider toutes les espèces.

## Equipement du groupe Rain

Le mode explicite `--party-equipment-once` lit une seule fois les equipements des quatre acteurs natifs, sans ecrire dans la memoire du jeu et sans creer de journal :

```powershell
.\.tools\sdk10\dotnet.exe tools\RainCombatCheck\bin\Release\net10.0\RainCombatCheck.dll --party-equipment-once
```
