# RainOverlay

RainOverlay est un overlay indépendant pour Monster Hunter Frontier Z. Il affiche des informations de combat et des données du chasseur dans une interface WPF transparente.

## Fonctionnalités

### Combat

- Affichage des PV courants de quatre emplacements de monstres, avec confirmation entre les échantillons.
- Résolution des noms à partir du catalogue local intégré.
- Suivi des pertes de PV observées, du total des dégâts observés et du DPS calculé sur une fenêtre de cinq secondes.
- Affichage des dégâts non attribués lorsque leur origine ne peut pas être établie de manière fiable.
- Reconnaissance de certaines consommations Ice Age et explosions Tonfa. Ces effets sont affichés séparément et ne sont pas ajoutés artificiellement au total des dégâts.
- Échantillonnage du combat indépendant du rendu, avec une période demandée de 10 ms. La fréquence d'affichage est réglable à 50 ou 100 ms ; l'intervalle réel dépend du temps nécessaire aux lectures.

### Interface

- HUD transparent et compact avec cartes de PV et graphique DPS sur 60 secondes.
- Courbes distinctes pour les dégâts observés, les effets collectifs confirmés et les dégâts non attribués.
- Mode combat compact activé par défaut.
- Onglet **Groupe** affichant les résistances élémentaires des membres validés.
- Nombres flottants affichés au premier plan, regroupés lorsque plusieurs variations de PV sont observées à très court intervalle.
- Menu séparé avec les sections Général, Affichage, Groupe, Équipement, Améliorations et Compatibilité.
- Widgets de PV déplaçables indépendamment depuis le mode édition. Leurs positions sont conservées.
- Opacité, taille, position et visibilité des éléments configurables.
- Paramètres enregistrés dans le répertoire de données utilisateur de l'application.
- Icône dans la zone de notification permettant de rouvrir le menu. Fermer le menu ne ferme pas le HUD ni la lecture.

### Équipement et personnage

- Onglet **Équipement** : ensemble équipé, décorations, effets des sigils et cuffs.
- Fiche du chasseur : défense, attaques du personnage et de l'arme, résistances, talents actifs, automatiques et Zénith.
- Onglet **Améliorations** : comparaison des niveaux et rangs Ferias, sélection de plusieurs pièces et cumul des matériaux connus.

Les champs qui ne peuvent pas être lus ou validés sont masqués plutôt que complétés par estimation. Les détails sont documentés dans :
- [Équipement](docs/equipment.fr.md)
- [Fiche du personnage](docs/character-sheet.fr.md)
- [Planificateur d'améliorations](docs/upgrade-planner.fr.md)

## Limites

Le premier niveau de PV lu n'est jamais considéré comme le maximum du monstre. En l'absence d'un maximum validé, le pourcentage et la barre proportionnelle ne sont pas affichés.

Les dégâts correspondent à des pertes de PV échantillonnées et non à un journal exhaustif des coups. Les variations entre les lectures, les soins, les phases, les chargements, les données illisibles et la connexion en cours de quête peuvent affecter le suivi.

Le DPS observé correspond à la somme des pertes de PV acceptées pendant les cinq dernières secondes, divisée par cinq. L'attribution individuelle n'est pas considérée comme fiable et n'est donc pas affichée comme une certitude.

Les statuts détaillés et la projection des dégâts au-dessus du monstre ne sont pas implémentés. Les dégâts sont présentés dans les cartes et dans une zone d'écran configurable.

Lorsqu'un identifiant de monstre n'est pas reconnu, ou qu'il nécessite un contexte de variante non validé, l'application affiche un identifiant générique. Aucun nom de variante n'est supposé.

Les totaux sont réinitialisés lors d'un changement de quête, de zone, d'étage, de composition visible du groupe ou lors d'une reconnexion. Un chargement invalide les valeurs et les lignes de base. La lecture continue uniquement dans la session explicitement connectée.

La fermeture du jeu ferme le handle de lecture et efface l'affichage. Une signature de jeu devenue inconnue arrête la connexion. La reconnexion n'est pas automatique.

## Sécurité et fonctionnement

- Manifest d'exécution `asInvoker`.
- Accès au processus limité aux droits de consultation et de lecture.
- Tailles et adresses vérifiées ; les lectures partielles sont refusées.
- Moteur validé avant chaque instantané métier.
- Aucune injection, aucun hook, aucune écriture mémoire, allocation distante ou élévation de privilèges.
- Aucune télémétrie ni mise à jour automatique.
- La mémoire nécessaire à l'application est allouée dans son propre processus.

## Compilation

Le projet cible Windows x86 et utilise WPF avec .NET 10.

Le script [scripts/Build.ps1](scripts/Build.ps1) restaure les dépendances, exécute les tests simulés puis compile l'application. Il ne lance ni le jeu ni l'application.

Le SDK .NET 10 est défini dans `global.json`. Le script accepte un chemin de SDK personnalisé avec le paramètre `-Dotnet`.

Les versions compilées sont conservées séparément afin de préserver les résultats de compilation et de tests associés à chaque version. Voir [le versionnement](docs/versioning.fr.md).

## Documentation technique

- [Architecture](docs/architecture.fr.md)
- [Vérification](docs/verification.fr.md)
- [Versionnement](docs/versioning.fr.md)
- [Persistance et disposition de l'interface](docs/layout-and-settings.fr.md)
