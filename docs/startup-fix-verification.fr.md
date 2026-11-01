# Correctif du démarrage 0.1.4 — 1er novembre 2026

## Problème et correction

La capture utilisateur montrait une exception de création XAML de `MainWindow`.
Son constructeur affectait `Owner = this` au menu et à la fenêtre des dégâts
avant l'affichage de la fenêtre principale. WPF interdit explicitement ce cas
et lève `InvalidOperationException` : voir la
[documentation Microsoft](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.owner).
L'ancienne version ne conservait que le message du conteneur XAML, sans journal
complet ; aucune pile de l'ancienne erreur n'est donc disponible.

Le rattachement est maintenant effectué au chargement de la fenêtre principale.
Le gestionnaire d'erreur affiche la cause profonde et écrit la chaîne complète
des exceptions avec version, date et architecture dans
`%LOCALAPPDATA%\RainOverlay\crash-*.log`, sans envoi réseau.

## Vérifications

- Build autonome Windows x86 depuis le commit propre
  `8f9ab83e321bcb1a5e129f33f17f351792a64ddb`.
- **100 tests simulés réussis**, aucun échec ni test ignoré, dont deux tests du
  diagnostic d'une exception de constructeur enveloppée et du rapport complet.
- **14 contrôles de versionnement** réussis et audit statique validé.
- Lancement de 0.1.4 pour terminer la demande explicite d'ouverture de l'utilisateur.
  Aucun lancement du jeu ou de sonde ; aucune connexion mémoire au jeu.
- Automatisation UI, limitée au processus de l'overlay : fenêtre principale
  `RainOverlay 0.1.4` accessible, boutons Fermer et Menu présents, menu ouvert.
- Fenêtre possédée `RainOverlay 0.1.4 — Configuration` accessible ; identité
  `0.1.4+8f9ab83e321bcb1a5e129f33f17f351792a64ddb` affichée.
- État observé : **Lecture arrêtée. Aucune connexion automatique.** Le bouton
  Connecter au jeu est présent et n'a pas été invoqué.
- Aucun journal de crash créé depuis ce lancement. L'instance corrigée est
  laissée ouverte, sans réessai automatique.

Les tests sur mémoire simulée précédents ne couvraient pas l'initialisation des
fenêtres WPF. Le contrôle interactif ci-dessus valide l'ouverture et le menu ;
il ne valide pas l'affichage des dégâts en jeu, le passage des clics, ni la
compatibilité permanente avec Rain. Les refus 048-119 et 012-22 restent pertinents.

## Artefact conservé

`artifacts/versions/0.1.4/win-x86/RainOverlay.exe`

SHA-256 : `FCD5819441F0C376C83DD37BC46DC4D317A43F8482D09D45CD30FE249D8F0D72`.
Le manifeste, les sources et les résultats TRX sont dans le même dossier.
Les anciennes versions sont conservées. Aucun push ni publication.
