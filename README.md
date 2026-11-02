# RainOverlay — MVP indépendant

Projet recréé dans `C:\save\perso\mhfzz-overlay`, à partir des lecteurs Rain du
projet `C:\save\perso\mhfz-overlay`. L'original et ses paramètres sont conservés.

**Ne pas considérer ce MVP comme accepté par la protection Rain.** Les refus
048-119 (`MHFZ_Overlay.exe`) et 012-22 ont déjà été signalés. Une sonde courte
capable de lire les PV ne valide pas une lecture permanente. Le nouveau nom
identifie l'application ; il ne corrige pas cette incompatibilité.

## Ce qui est implémenté

- PV courants de quatre emplacements de monstres, avec confirmation entre échantillons.
- Noms issus du catalogue local de l'ancien overlay, résolus à partir de
  l'identifiant déjà validé. Aucun lecteur mémoire ou accès réseau supplémentaire.
- Pertes de PV observées par monstre, total observé et DPS sur une fenêtre de 5 s.
- Parties renseignées dans le catalogue d'origine : noms en petit sous les PV
  globaux, sans maximum ni pourcentage déduit. Données indisponibles masquées.
- Groupe et compagnons : identité d'emplacement, nom et résistances lorsqu'ils
  sont lisibles et cohérents. **Aucune attribution estimée n'est affichée** :
  sans preuve d'auteur, la perte de PV reste non attribuée et le DPS individuel
  reste indisponible. Les noms et défenses élémentaires restent consultables.
- Consommations Ice Age et explosions Tonfa reconnues par les lecteurs Rain
  d'origine : canal DoT/équipe séparé, sans ajout de dégâts calculés au total.
- Échantillonnage de combat séparé du rendu, période demandée de 10 ms ;
  l'affichage reste réglable à 50/100 ms. L'intervalle effectif dépend des lectures.
- HUD WPF transparent avec cartes compactes inspirées de HunterPie : PV du
  monstre et graphique DPS sur 60 secondes. Courbes distinctes pour le total
  observé, les effets collectifs confirmés et le non attribué.
  Aucun widget sans données fiables n'est affiché.
- Mode combat compact activé par défaut, sans résistances ni mentions
  d'emplacement. Aucun panneau individuel estimé n'est affiché. Le graphique
  reste masqué avant les premiers dégâts observés.
  Largeur du panneau : 320 px ; tracé du graphique : 85 px de haut.
  Le menu Affichage permet de revenir à une présentation plus large.
- Onglet **Groupe** dans le menu : résistances feu, eau, foudre, glace et dragon
  des membres validés, sans les réintroduire dans le HUD de combat.
- Nombres flottants au premier plan : trois maximum, durée de 0,8 seconde,
  légère montée et fondu, sans fond ni capture des clics. Les baisses de PV
  observées rapprochées sont regroupées pendant 120 ms, sans doublon.
  Ils apparaissent seulement quand le jeu connecté est au premier plan.
  Le menu Affichage permet de les désactiver et de régler position et taille.
- Menu dans une fenêtre séparée : Général, Affichage, Groupe, Équipement,
  Améliorations et Compatibilité.
  Fermer ou réduire masque tout le menu, sans bandeau permanent « RAIN / Menu ».
  Un clic sur l'icône RainOverlay dans la zone de notification le rouvre.
  Fermer le menu laisse le HUD et la lecture actifs. Contrôles de connexion,
  arrêt, opacité, groupe, dégâts, fréquence et signalement d'incompatibilité.
- Chaque widget PV peut être déplacé indépendamment depuis le mode édition
  du menu Affichage. Les positions sont enregistrées après glisser-déposer.
  Sans données, des repères de placement apparaissent seulement en mode édition.
- Paramètres isolés sous `%LOCALAPPDATA%\RainOverlay`, communs aux versions,
  avec sauvegardes et protection des champs inconnus lors d'un retour en arrière.
  Voir [le déplacement et la persistance](docs/layout-and-settings.fr.md).
- Mutex propre à RainOverlay. Les autres overlays ne sont ni bloqués ni fermés.
- En cas d'erreur, le dialogue affiche la cause profonde et indique le journal
  complet sous `%LOCALAPPDATA%\RainOverlay\crash-*.log` (aucun envoi réseau).
- Palette sombre unifiée avec contrôles et états sélectionnés contrastés.
  L'opacité règle uniquement les fonds du HUD, entre 80 et 100 %, sans atténuer
  les textes. Les nombres flottants gardent leur contour sombre et leur fondu.

- Onglet **Équipement** : ensemble local, décorations, effets des sigils et cuffs.
  Champs inconnus masqués ; voir [le relevé et les limites](docs/equipment.fr.md).

- Fiche du chasseur dans le menu : défense, attaques de personnage et d’arme
  distinctes, résistances, talents actifs/automatiques/Zénith et icônes de pièces.
  Voir [les lectures vérifiées et champs indisponibles](docs/character-sheet.fr.md).

- Onglet **Améliorations** : comparaison de niveaux/rangs Ferias, sélection de
  plusieurs pièces et cumul des matériaux connus. Icônes Ferias et sauvegarde
  des comparaisons ; [provenance et limites](docs/upgrade-planner.fr.md).

## Limites explicites

Le premier PV lu n'est **jamais** utilisé comme maximum. Sans maximum validé,
le pourcentage et la barre proportionnelle sont masqués. Les statuts détaillés (poison, rage,
paralysie, etc.) et la projection au-dessus du monstre ne sont pas implémentés :
les dégâts sont visibles dans sa carte et dans une zone d'écran réglable,
sans suivi du point d'impact ni attribution forcée à un joueur.
Un identifiant absent du catalogue ou nécessitant un contexte de variante non
validé reste affiché comme « Monstre ID ». Aucun nom de variante n'est supposé.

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
La version **0.1.17** utilise le dossier immuable
`artifacts\versions\0.1.17\win-x86`. Chaque build conserve son manifeste, ses
sources et ses résultats de tests. Les versions précédentes restent disponibles.
Voir [les commandes de versionnement et de rétro-développement](docs/versioning.fr.md).
Une application autonome WPF embarque le runtime, ce qui explique la taille du
binaire malgré l'absence de dépendances tierces dans l'application.

Consulter [l'architecture](docs/architecture.fr.md) et le
[rapport de vérification](docs/verification.fr.md). L'ouverture du HUD et du menu
est vérifiée pour [le correctif 0.1.4](docs/startup-fix-verification.fr.md).
Le rendu en jeu et la compatibilité permanente restent à valider **après une
demande explicite de lancement**. Rien n'est publié et aucun commit n'est poussé.

Références visuelles consultées : widgets officiels
[Monstre](https://docs.hunterpie.com/posts/monster-widget/) et
[DPS](https://docs.hunterpie.com/posts/damage-meter-widget/) de HunterPie ;
`ConfigWindow.xaml` et `CatppuccinMocha.xaml` de l'ancien projet pour le menu.
Aucun code, logo, icône ou autre asset HunterPie n'est embarqué.
