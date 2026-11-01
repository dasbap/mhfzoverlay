# Reconstruction Rain

Source conservée : `C:\save\perso\mhfz-overlay`. Aucun fichier de configuration,
capture ou donnée personnelle n'est importé. Aucun AGENTS.md trouvé dans les dépôts
ou leurs répertoires parents. CONTRIBUTING.md et les notes Rain ont été consultés.

Le projet initial associe WPF/MVVM, lecteurs mémoire, graphiques, Discord, WebView,
mise à jour automatique et ressources volumineuses. Cette reconstruction conserve
uniquement les lecteurs Rain HGE, leurs signatures et le suivi prudent des pertes
de PV. Les fichiers dérivés gardent leur namespace pour faciliter la comparaison.
La licence MIT initiale est conservée à la racine.

Révision source : `9aa628338af069b10aa4516e9db544b5499a72a7`, avec des
modifications locales déjà présentes (dont le relais Rain). Les empreintes
`source-hashes.json` identifient les fichiers réellement lus. Aucun changement
de ces fichiers n'a été effectué dans le dépôt source.

`RainOverlay.Core` : validation moteur, lecture seule, instantanés immuables,
suivi dégâts indépendant de WPF. `RainOverlay.App` : affichage et paramètres propres.
Les tests ne recherchent ni ne lisent le processus du jeu.

L'interface comporte un contrôleur de session et de statistiques (`MainWindow`),
un menu indépendant (`ControlsWindow`), quatre widgets PV (`HpWidgetWindow`)
et la couche des nombres flottants. Le contrôleur est masqué sans données et
ne conserve aucun bandeau de commande. L'accès au menu passe par `TrayMenu`.
Fermer ou réduire le menu le masque entièrement, sans interrompre la lecture.
Les widgets PV se déplacent individuellement pendant le mode édition ; leurs
coordonnées sont sauvegardées. Sans données, ce mode montre uniquement des repères
de configuration, retirés lorsqu'il est désactivé ou que le menu est masqué.
Le rattachement `Owner` des fenêtres secondaires est différé à l'événement
`Loaded` de la fenêtre principale. Le constructeur ne lui attribue plus de
fenêtres possédées avant son affichage : WPF refuse un propriétaire non encore
affiché, comme le précise sa
[documentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.owner).
En cas d'échec de construction XAML, `CrashDiagnostics` conserve la chaîne des
exceptions et la pile dans un journal local ; le dialogue présente la cause
profonde, plutôt que le seul message du conteneur XAML.

`DpsHistory` conserve au plus 241 échantillons, un toutes les 250 ms sur 60 s.
L'absence de données efface l'historique sans ajouter de zéros. `DpsChart` dessine
les courbes en WPF : total observé blanc, joueurs estimés colorés en pointillés,
avec interruption des courbes entre données absentes ou espacées de plus d'une
seconde. La barre de PV proportionnelle nécessite un maximum validé.

`FloatingDamageFeed` transforme les augmentations des pertes de PV par monstre
en événements visuels, sans utiliser le dernier coup persistant comme déclencheur.
Il garde trois événements pendant 800 ms et regroupe ceux d'un même monstre
pendant 120 ms. Connexion initiale, retour d'une indisponibilité ou pause de plus
de 250 ms : nouvelle ligne de base, sans rejouer les dégâts précédents.

`FloatingDamageWindow` est une petite fenêtre indépendante, au premier plan,
sans fond, sans activation et transparente aux clics. Les styles Win32 sont
appliqués uniquement à son propre handle, obtenu par `WindowInteropHelper(this)`.
Aucun style ou contenu de la fenêtre du jeu n'est modifié. `GameViewport` utilise
uniquement des requêtes de fenêtre pour obtenir la zone cliente du jeu connecté
au premier plan. La position est choisie par l'utilisateur dans cette zone,
sans prétendre connaître le point d'impact. Hors du jeu, la fenêtre est masquée.
Le timer visuel unique est arrêté à l'expiration des nombres et à la fermeture.

Le passage des clics repose sur le comportement des fenêtres WPF avec transparence
et du style `WS_EX_TRANSPARENT` décrit par
[Microsoft](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features).
Le rendu, le focus, le passage effectif des clics et les configurations multi-écrans
restent à vérifier lors d'un lancement autorisé. Le rendu sur un plein écran
exclusif n'est pas garanti.

Différences avec les lecteurs repris : contrôle des tailles à chaque entrée,
limite de taille des lectures à 1 Mio, noms indisponibles explicitement marqués,
suppression de l'estimateur compagnon inutilisé et du maximum PV inféré,
invalidation de l'échantillon stable lorsqu'il est indisponible. Les chaînes actives ne passent
jamais par une bibliothèque offrant l'écriture en mémoire.

Le moteur est reconnu par métadonnées PE et sept empreintes SHA-256. La variante
Rain du 31 octobre 2026 exige aussi l'empreinte de son relais connu. Il s'agit
seulement de lire ce code existant, jamais de créer un relais ou de le modifier.
Les signatures sont revérifiées avant chaque instantané. Les lectures de découverte
et de signatures précèdent nécessairement la validation ; aucune donnée de jeu
n'est lue avant validation. Moteur inconnu ou ambigu : arrêt des lectures métier.

Le handle utilise uniquement QUERY_INFORMATION et VM_READ (0x410), sans privilège
debug. Aucun hook, injection, écriture, allocation distante, réseau ou élévation.
La mémoire de l'overlay est celle de son propre processus .NET.

La compatibilité permanente reste non validée. Rain a déjà fermé le jeu avec
048-119 (MHFZ_Overlay.exe) et 012-22. Un nom différent ne résout pas cette
incompatibilité. Ne pas masquer l'application ni contourner la protection.

SettingsStore conserve un fichier durable de preferences, un fichier compatible avec les anciennes versions, des sauvegardes et un historique par version. Les nouveaux champs absents du fichier ancien sont recuperes depuis la copie durable. Voir layout-and-settings.fr.md et layout-settings-verification.fr.md.
