# Vérification 0.1.6 — 1er novembre 2026

Build Windows x86 autonome depuis le commit propre
`3876b8b12c901646aae636a7d9cd7f2fac661eab`, archivée avec ses sources et son TRX.
**122 tests réussis**, aucun échec ou test ignoré, **14 contrôles de versionnement**
et audit statique validés. Aucun push ni publication.

Les sept tests de persistance supplémentaires vérifient :

- les quatre positions et les options après sauvegarde/rechargement ;
- une réécriture par un ancien binaire ne connaissant pas les nouveaux champs ;
- la conservation d'un champ JSON futur imbriqué ;
- la récupération des sauvegardes, avec l'un des fichiers ou les deux corrompus ;
- le maintien du dernier état d'une version lors du passage à la suivante ;
- les coordonnées invalides et les moniteurs à coordonnées négatives.

Le lancement de la nouvelle interface a été vérifié sans connexion au jeu par
l'agent. Le menu est accessible, le mode édition expose les quatre widgets PV,
et leurs coordonnées courantes ont été retrouvées dans `preferences-v1.json`.
Le fichier `settings-history/0.1.6.json` est présent. Le menu de configuration
a ensuite été constaté masqué, sans bandeau de commande permanent. Les widgets
de données ne font pas partie du menu et restent visibles lorsque les données
et les options l'autorisent.

Une tentative de déplacement natif de vérification a eu lieu alors que le mode
édition n'était plus actif ; elle ne valide pas un glisser-déposer utilisateur.
Ce déplacement temporaire du widget PV 1 a été restauré à sa position enregistrée.
Les manipulations ont été arrêtées quand une utilisation active de l'overlay
a été constatée. La fermeture de l'application n'a pas été imposée et la lecture
en cours a été laissée intacte. Aucun bouton Connecter au jeu n'a été invoqué
par ces vérifications.

Le masquage du menu a été observé. L'icône de notification est créée via NotifyIcon ;
son clic de réouverture n'a pas été automatisé pendant cette utilisation. Selon
Windows, elle peut se trouver dans le volet des icônes masquées près de l'horloge.
Le glisser-déposer physique et une fermeture/réouverture complète en cours de
lecture n'ont pas été forcés. Les allers-retours de version sont testés sur des
fichiers temporaires, sans altérer les paramètres du projet historique.

Aucun journal de crash créé depuis le lancement de 0.1.6. Cela ne constitue pas
une validation de compatibilité permanente avec Rain.

SHA-256 : `76F2B92B2CF35C0742ECFBF46C22BF7537349E9C927586D5A6F1D66A98D56937`.
Fichier : `artifacts/versions/0.1.6/win-x86/RainOverlay.exe`.
