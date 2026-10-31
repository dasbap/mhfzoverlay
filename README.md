# RainOverlay — MVP indépendant

Projet recréé dans `C:\save\perso\mhfzz-overlay`, à partir des lecteurs Rain du
projet `C:\save\perso\mhfz-overlay`. L'original et ses paramètres sont conservés.

**Ne pas considérer ce MVP comme accepté par la protection Rain.** Les refus
048-119 (`MHFZ_Overlay.exe`) et 012-22 ont déjà été signalés. Une sonde courte
capable de lire les PV ne valide pas une lecture permanente. Le nouveau nom
identifie l'application ; il ne corrige pas cette incompatibilité.

## Ce qui est implémenté

- PV courants de quatre emplacements de monstres, avec confirmation entre échantillons.
- Pertes de PV observées par monstre, total observé et DPS sur une fenêtre de 5 s.
- Groupe et compagnons : identité d'emplacement, nom et résistances lorsqu'ils
  sont lisibles et cohérents. Dégâts attribués et DPS individuels affichés comme
  **estimations**, avec une catégorie non attribuée. Aucun partage proportionnel inventé.
- Fenêtre WPF transparente, au premier plan, déplaçable par son en-tête et
  redimensionnable. Menu : connexion manuelle, arrêt, opacité, groupe, dégâts,
  fréquence de lecture et signalement manuel d'incompatibilité.
- Paramètres isolés : `%LOCALAPPDATA%\RainOverlay\settings-v1.json`.
- Mutex propre à RainOverlay. Les autres overlays ne sont ni bloqués ni fermés.

## Limites explicites

Le premier PV lu n'est **jamais** utilisé comme maximum. Sans maximum validé,
le pourcentage reste indisponible. Les statuts détaillés (poison, rage,
paralysie, etc.) et la projection au-dessus du monstre ne sont pas implémentés :
les dégâts sont visibles dans sa carte du panneau, pas à sa position en jeu.
Les monstres utilisent leur identifiant numérique, sans base de noms embarquée.

Les dégâts sont des **pertes de PV échantillonnées**, pas un journal exhaustif
des coups. Les variations entre lectures, les soins, les phases, les chargements,
les données illisibles et la connexion en cours de quête peuvent limiter le suivi.
Le DPS observé = somme des pertes acceptées durant les 5 dernières secondes / 5.
L'attribution individuelle reste estimée, même quand les pointeurs et compteurs
sont cohérents. Les effets différés spécifiques ne sont pas attribués par un
lecteur dédié dans ce MVP ; conserver les valeurs inconnues est préférable à
une attribution forcée. Les totaux sont réinitialisés à chaque changement de
quête, zone, étage ou composition visible du groupe, ainsi qu'à chaque reconnexion.

La fermeture du jeu ferme le handle et efface l'affichage. Une signature devenue
inconnue arrête la connexion. Aucune reconnexion automatique. Un chargement
efface les valeurs et invalide les lignes de base ; la lecture continue seulement
dans la session déjà explicitement connectée.

## Garanties de conception

Manifest `asInvoker`, handle `0x410` (query/read), tailles et adresses vérifiées,
refus des lectures partielles, moteur validé avant chaque instantané métier.
Pas d'injection, hook, écriture, allocation distante, privilège debug, masquage,
contournement de protection, télémétrie ou mise à jour automatique. Toute mémoire
nécessaire à l'overlay est allouée dans son propre processus.

## Compilation et vérification

Voir `scripts/Build.ps1`. Le script restaure, lance uniquement les tests simulés,
puis compile une application Windows x86 autonome. Il ne lance ni jeu ni overlay.
Le SDK .NET 10 est fixé dans `global.json`. La copie locale utilisée ici est
`.tools\sdk10\dotnet.exe`, à fournir au paramètre `-Dotnet` du script.
Une application autonome WPF embarque le runtime, ce qui explique la taille du
binaire malgré l'absence de dépendances tierces dans l'application.

Consulter [l'architecture](docs/architecture.fr.md) et le
[rapport de vérification](docs/verification.fr.md). Les contrôles interactifs,
l'affichage réel et la compatibilité permanente restent à valider **après une
demande explicite de lancement**. Rien n'est publié et aucun commit n'est poussé.
