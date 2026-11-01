# Placement, menu et préférences — 0.1.6

## Déplacer les widgets PV

Dans **Affichage**, cocher **Déplacer les barres de PV par glisser-déposer**.
Quatre widgets indépendants deviennent déplaçables directement à l'écran.
Leur position est sauvegardée après le déplacement. Une fois le mode désactivé,
ils transmettent les clics au jeu et affichent seulement les données validées.

Sans monstre lisible, le mode édition montre uniquement des repères « PV 1 » à
« PV 4 », jamais des valeurs de démonstration. Ces repères disparaissent à la
sortie du mode édition ou à la fermeture du menu. Les coordonnées d'écran sont
conservées, y compris sur un moniteur placé à gauche ; une position hors des
écrans actuels est ramenée dans le bureau visible à l'ouverture du widget.

## Fermer ou réduire le menu

La fermeture et la réduction masquent la fenêtre de configuration. Aucun
bandeau « RAIN / Menu » n'est laissé à l'écran. Les PV, le groupe et le graphique
restent visibles seulement lorsqu'ils ont des données et que leur option est
activée. Un clic sur l'icône RainOverlay dans la zone de notification rouvre le
menu. Son menu contextuel propose également l'édition des PV et **Quitter**.
L'icône est retirée lors de la fermeture de l'application.

L'intégration utilise NotifyIcon du runtime Windows de .NET, sans hook global,
raccourci intercepté, modification du jeu ou dépendance tierce. Les styles
interactifs et transparents sont appliqués aux seules fenêtres WPF de l'overlay.

## Conservation lors des fermetures et changements de version

Les paramètres restent sous `%LOCALAPPDATA%\RainOverlay`, indépendamment du
dossier du binaire :

- `settings-v1.json` : fichier compatible avec les versions précédentes.
- `preferences-v1.json` : copie durable contenant aussi les positions et les
  champs ignorés ou supprimés par un ancien binaire.
- `.bak` : dernière copie valide avant écriture.
- `settings-history/<version>.json` : dernier état enregistré par chaque version.

Au chargement, les préférences durables sont fusionnées avec les valeurs
présentes dans le fichier compatible. Une ancienne version peut donc modifier
ses réglages connus sans effacer définitivement les réglages plus récents.
Au retour sur 0.1.6 ou une version compatible ultérieure, les champs absents du
fichier ancien sont récupérés depuis la copie durable. Les champs JSON inconnus
sont conservés. Les sauvegardes se font à chaque changement et à la fermeture.

Une ancienne version ne sait pas afficher les widgets qu'elle n'implémente pas ;
elle ne les acquiert pas automatiquement. Leurs positions et préférences sont
cependant retrouvées quand on revient sur une version qui les prend en charge.
Ne pas supprimer le dossier de préférences si l'on veut conserver cet historique.
Les changements de schéma incompatibles futurs demanderont une migration dédiée.

Les tests utilisent des dossiers temporaires propres : fermeture/rechargement,
réécriture par un ancien schéma, champs futurs inconnus, fichiers corrompus,
sauvegardes et historique par version. Aucun fichier du projet historique ni
de ses données utilisateur n'est importé ou modifié.
