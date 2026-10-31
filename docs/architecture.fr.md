# Reconstruction Rain

Source conservée : `C:\save\perso\mhfz-overlay`. Aucun fichier de configuration,
capture ou donnée personnelle n'est importé. Aucun AGENTS.md trouvé dans les dépôts
ou leurs répertoires parents. CONTRIBUTING.md et les notes Rain ont été consultés.

Le projet initial associe WPF/MVVM, lecteurs mémoire, graphiques, Discord, WebView,
mise à jour automatique et ressources volumineuses. Cette reconstruction conserve
uniquement les lecteurs Rain HGE, leurs signatures et le suivi prudent des pertes
de PV. Les fichiers dérivés gardent leur namespace pour faciliter la comparaison.
La licence MIT initiale est conservée à la racine.

`RainOverlay.Core` : validation moteur, lecture seule, instantanés immuables,
suivi dégâts indépendant de WPF. `RainOverlay.App` : affichage et paramètres propres.
Les tests ne recherchent ni ne lisent le processus du jeu.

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
