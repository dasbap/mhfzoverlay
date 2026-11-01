# Défenses élémentaires dans le menu — 0.1.9

L'onglet **Groupe** présente un tableau Membre / Type / Feu / Eau / Foudre /
Glace / Dragon. Les joueurs et compagnons sont distingués. La table est
indépendante des options du HUD, du mode compact et de l'existence de dégâts.
Les résistances ne sont pas réintroduites dans les panneaux de combat.

La source reste `RainPartyReader.Member.Resistances`, déjà transmise par
`PartyReading`. Aucun nouvel offset, accès mémoire ou droit de processus.
L'ordre des cinq valeurs suit celui du lecteur existant. Une ligne n'apparaît
que si les cinq valeurs sont disponibles, finies et dans la plage acceptée
par ce lecteur. Un zéro validé reste affiché comme zéro ; une donnée absente
ne devient pas une ligne de zéros. Les valeurs négatives sont conservées.

Les lignes sont mises à jour avec les instantanés et retirées à la fermeture
du jeu, à l'arrêt de lecture ou lors d'une invalidation de contexte. Si aucune
ligne n'est validée, le tableau est masqué. Le texte d'aide dans le menu reste
visible. Le lecteur actuel ne fournit pas de groupe hors quête : il ne faut
pas attendre un tableau rempli en ville à partir de données non validées.

Le style utilise la même palette et les mêmes couleurs de sélection que le
reste du menu. Les lignes stables ne sont pas réaffectées à chaque rafraîchissement,
pour éviter les réinitialisations de sélection inutiles.

Huit tests de projection couvrent l'ordre des éléments, les joueurs et compagnons,
les valeurs nulles/négatives valides, les tableaux incomplets, les données non
finies ou hors plage, l'ordre des membres et l'effacement du tableau. Les tests
portent uniquement sur des instantanés simulés. Aucun redémarrage de l'overlay
en combat ni activation de sa connexion n'est nécessaire pour ces vérifications.
