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

L'interface utilise deux fenêtres : `MainWindow` conserve le HUD et la session
de lecture ; `ControlsWindow` contient seulement les contrôles, l'état de
connexion et les informations de compatibilité. Fermer le menu le masque et
n'interrompt pas la lecture. Fermer le HUD libère la session et ferme le menu.
Les panneaux sans données sont repliés, sans texte de remplacement. En ville,
seule la petite poignée d'accès au menu reste visible.

`DpsHistory` conserve au plus 241 échantillons, un toutes les 250 ms sur 60 s.
L'absence de données efface l'historique sans ajouter de zéros. `DpsChart` dessine
les courbes en WPF : total observé blanc, joueurs estimés colorés en pointillés,
avec interruption des courbes entre données absentes ou espacées de plus d'une
seconde. La barre de PV proportionnelle nécessite un maximum validé.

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
