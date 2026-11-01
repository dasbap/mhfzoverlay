# Parties et présentation compacte — 0.1.13

À la demande de l'utilisateur, l'affichage des parties est étendu depuis le
Plesioth à tous les identifiants dont la table d'origine fournit des noms.
Il s'agit de **139 identifiants** dans les 46 groupes EZlion importés.
Un identifiant sans correspondance, ou dont toutes les parties sont
`None`/`?`, reste sans lignes de parties. Aucune correspondance n'est
reconstruite à partir d'un monstre voisin ou d'un nom similaire.

Cette extension réutilise la disposition historique du moteur reconnue et
les noms d'origine acceptés par l'utilisateur. **Seul le Plesioth a été
contrôlé en direct sur Rain.** Une valeur lisible et cohérente ne prouve pas
à elle seule que chaque variante conserve la même sémantique. Les autres
espèces restent à comparer en combat ; les valeurs non fiables signalées
devront être retirées plutôt que remplacées par une estimation.

Chaque widget présente désormais, dans cet ordre :

1. Nom du monstre en petit (12 points), sans numéro `#01`/`#02`.
2. PV globaux en grand (27 points).
3. Noms et valeurs actuelles des parties en petit (11 points), sur deux
   colonnes immédiatement sous les PV. Les traductions G/D indiquent gauche
   et droite. Les noms trop longs sont tronqués ; le nom complet reste dans
   l'infobulle accessible lorsque le widget est interactif.

L'option du menu Affichage masque ou montre ces lignes. Elle est persistée
avec les autres préférences, séparément du projet original. Les positions
enregistrées du widget restent utilisées. Les détails de dégâts du mode
étendu viennent après les parties ; ils ne coupent pas cette présentation.

Les vérifications de signatures, contexte, entité et cohérence restent en
place. Les valeurs manquantes sont masquées sans conserver la dernière
lecture. Les maximums et pourcentages ne sont pas déduits. Le mot 65535 et
les parties non nommées sont exclus. Zéro lu n'est pas déclaré « cassé ».
Les compteurs de parties n'alimentent pas le DPS et ne sont pas ajoutés aux
PV globaux. Les futurs maximums nécessiteront une source distincte validée.

Les tests supplémentaires comparent plusieurs ordres de parties (dont
tête en position 6 pour l'ID 17, en position 7 pour les ID 1 et 21) et
vérifient que chaque valeur reste attachée à son indice. Les cas inconnus,
espèces incohérentes, lectures indisponibles et entités remplacées restent
masqués. Aucun lancement de cette nouvelle interface ni nouvelle sonde
n'est effectué par cette modification.

## Vérification

`scripts/Build.ps1` a compilé la version autonome Windows x86 depuis le
commit propre `8a470b0`, avec **184 tests simulés réussis**, 14 contrôles de
versionnement et audit statique validés. Aucun avertissement de compilation.
Archive immuable : `artifacts/versions/0.1.13/win-x86`, contenant les sources
exactes, le rapport de tests, les licences et le manifeste de build.
SHA-256 de l'exécutable :
`08548494CDAE4161EDB1389E0CA97132D4DAB3F0DB63C61240A7913241533548`.
L'interface n'a pas été lancée pour vérification visuelle : l'instance en
cours est laissée intacte. Aucun push ou publication.
