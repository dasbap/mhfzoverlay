# Vérification de la version 0.1.15

Sources : commit 96fcc11. Compilation locale par scripts/Build.ps1 avec le SDK
10.0.403, depuis un arbre propre. 266 tests simulés réussis, 14 contrôles de
versionnement réussis, audit statique réussi ; publication Windows x86 autonome.
La première tentative de restauration avait échoué faute d'accès à NuGet ;
la relance avec accès réseau a réussi sans désactiver le contrôle NuGet.

Archive immuable : artifacts/versions/0.1.15/win-x86.
SHA256 RainOverlay.exe :
63AC84DE74A37E6F004132F23D2E537BEE9ED0FF5FBE6F27B04A0332F2B1BA86.
Sources.zip, build.json, hashes et rapport TRX sont archivés avec le binaire.

Les nouveaux tests couvrent : refus du moteur inconnu avant le bloc équipement,
lectures partielles des blocs requis, contexte nul, autre joueur local, équipement
modifié pendant la lecture, sigil/cuff instable, noms inconnus, absence de niveau
inventé et arrêt des lectures hors de la page. Ils ne prouvent pas les offsets
pour tous les types d'armes ni l'acceptation d'un overlay permanent.

Deux acquisitions ponctuelles autorisées sur le jeu déjà ouvert ont lu l'ensemble
local et ses décorations, sigil et cuff. Les pièces et le sigil ont été confirmés
par l'utilisateur ; le cuff correspond à sa capture. Le processus client était
encore présent après les relevés. Cela ne garantit pas l'absence de rejet différé.
Ni le jeu ni l'overlay n'ont été lancés ou redémarrés pendant ce travail.
Aucune écriture mémoire, injection, allocation distante ou élévation Windows.
L'ancien projet et ses paramètres ont été conservés. Aucun push ni publication.

Voir equipment.fr.md pour la provenance et les limites des champs, notamment
les niveaux d'armure non validés, les équipements alliés absents et les noms
historiques du catalogue. La nouvelle page WPF est compilée, mais son rendu
interactif n'a pas été vérifié en ouvrant cette nouvelle version.
