# Reprise des chemins de dégâts Rain — 0.1.14

L'utilisateur a demandé de reprendre le reste du système multijoueur/DoT
développé pour Rain, puis précisé **« pas d'estimation »**. Cette dernière
consigne limite ce qui peut être publié dans le HUD, même quand le moteur
de diagnostic retrouve un auteur candidat.

## Comparaison avec l'ancien projet

Avant modification, `ObservedHealthDamageTracker.cs` était identique octet
pour octet dans les deux projets, SHA-256
`870B76B89E9B892DEF89B8082493624D607AD6B679C983188EFC7AD773E0F094`.
Le nouveau collecteur ne branchait pas les effets et utilisait toujours la
condition stricte de contribution. L'ancien `RainHealthDamageSampler`
prélevait les données toutes les 10 ms, séparément de l'interface, et
distinguait local+compagnons et groupe avec d'autres humains.

Les composants suivants ont été repris sans ajouter les dépendances de
l'ancien overlay. Leurs empreintes d'origine sont dans `source-hashes.json` :

| Composant | Rôle |
| --- | --- |
| RainIceAgeDamageReader | Accumulateur différé, défense et source native éventuelle |
| ObservedIceAgeDamage | Consommation confirmée par une perte de PV exacte |
| RainTonfaBlastReader | Cumuls, explosions, tables de parties et paramètres natifs |
| ObservedTonfaBlast | Reconnaissance d'une explosion complète, sans auteur supposé |

Les lecteurs importés enveloppent maintenant chaque accès dans
MemoryReadGuard et vérifient les plages d'entité et de base moteur. Les
pointeurs nuls/invalides et les lectures partielles sont rejetés. Le contexte,
les signatures exactes et l'identité d'entité sont contrôlés par Telemetry ;
les PV et l'identité sont relus après les lectures d'effets pour rejeter les
changements intervenus pendant l'acquisition. Un échec invalide les baselines
et les effets en attente de cet emplacement. La disparition d'un monstre
n'efface plus les baselines des autres monstres.

Le slot local natif est lu par une chaîne protégée, avec comparaison du
pointeur de contexte et de l'indice avant/après. Les règles d'origine pour
solo/compagnons et humains sont conservées dans le moteur de candidats.
Les emplacements restent natifs : aucune supposition « le joueur local est
toujours zéro ». Une lecture locale absente ou un trou de groupe impose la
règle stricte. Ces indices ne constituent pas un journal autoritatif de coups.

## Aucune attribution estimée publiée

Les pertes de PV échantillonnées constituent les montants observés. Les
calculs natifs de défense/consommation servent uniquement à reconnaître une
perte déjà observée ; aucun montant calculé n'est ajouté aux dégâts globaux.

Les compteurs de contribution et le dernier descripteur de collision ne
prouvent pas à eux seuls quelle part d'une baisse agrégée appartient à chaque
joueur. Les attributions candidates du tracker restent internes pour
diagnostic et comparaison avec l'ancien système. Elles ne sont publiées ni
comme dégâts individuels, ni comme DPS, ni comme courbes de joueurs.
Les champs historiques AttributedLoss/EstimatedDps du groupe restent nuls
dans les instantanés produits. Les consommateurs visuels ignorent également
ces anciennes estimations si un instantané de diagnostic en contient.

`ObservedDamageChannels` conserve tous les montants observés :

`total observé = DoT/effets d'équipe confirmés + non attribué`.

La partie non attribuée inclut les anciens candidats personnels, sans perte
de dégâts ni transformation en zéro. Le DPS est une somme de pertes observées
sur cinq secondes divisée par cinq, pas une prévision. Les DPS individuels
restent indisponibles tant qu'un lecteur ne fournit pas une preuve d'auteur
et de montant suffisante. Les identités et défenses élémentaires restent
consultables dans Groupe.

Les confirmations Ice Age/Tonfa échouent pour les trous, changements de
paramètres, sources ambiguës ou pertes mélangées non reconnues. Ces pertes
restent non attribuées. Le poison et les autres effets sans chemin de preuve
spécifique ne sont pas nommés à partir de leur simple rythme. Un effet
collectif confirmé n'est pas distribué arbitrairement aux joueurs/bots.

## Acquisition séparée du rendu

SnapshotPump exécute un seul worker à période demandée de 10 ms, sans
chevauchement ni file de callbacks. Une lecture lente ne garantit pas 100
échantillons/s ; la fenêtre de preuve de 60 ms n'est pas élargie pour masquer
les pertes d'observation. L'interface lit les instantanés à 50/100 ms.
L'option du menu est renommée « Fréquence d'affichage ».

La fermeture du client, la signature inconnue ou une exception arrête le
worker et libère le handle de lecture. Une reconnexion crée une session
distincte ; un ancien worker ne peut pas lire la nouvelle. L'arrêt masque les
derniers instantanés, y compris quand il survient entre deux rafraîchissements
UI. Un instantané vieux de plus de 250 ms devient indisponible. Aucune relance
du jeu ni de la lecture après un arrêt n'est ajoutée.

Le graphe contient le total observé, les DoT/effets d'équipe confirmés et le
non attribué, avec des lignes distinctes et une légende. Les nombres flottants
restent issus des pertes de PV confirmées du monstre. Aucun nombre personnel
estimé n'est rendu. Le mode compact garde le détail DoT/non attribué uniquement
lorsque les totaux correspondants sont positifs.

## Vérification et limites

Les quatre fichiers de tests d'origine IceAgeDamageTests, TonfaBlastTests,
DeferredDotTimingTests et TeamOverallDamageTests sont repris pour comparer
les consommations, arrondis, délais, conflits et la conservation du total.
Les nouveaux tests couvrent les lecteurs protégés, le slot local natif,
les règles de groupes, l'intégration DoT dans Telemetry, les chargements,
les baselines indépendantes, la suppression des estimations publiées,
les canaux du graphe et le cycle de vie du worker simulé (pas de lecture
concurrente, arrêt, erreur, fraîcheur et données en vol).

Cette version n'est pas testée par lancement de l'interface ou sonde en
direct. La fréquence effective, les cas d'effets réels et l'acceptation d'une
lecture permanente par Rain restent à vérifier sur demande explicite.
Le projet original, les anciennes archives et l'instance en cours restent
intacts. Aucun push ni publication.

`scripts/Build.ps1` a validé **252 tests simulés**, 14 contrôles de
versionnement et l'audit statique, puis compilé Windows x86 autonome sans
avertissement depuis le commit propre `f7dac00`. Archive immuable :
`artifacts/versions/0.1.14/win-x86`, avec sources, résultats et manifeste.
SHA-256 de l'exécutable :
`253D4A58DC704FAD02E3020A3CAF3E98CE02E8727377483732A911D87216454A`.
La sonde de diagnostic mise à jour compile séparément sans avertissement ;
elle n'a pas été lancée. Les nouveaux chemins et leur fréquence effective
restent à vérifier en direct sur demande de l'utilisateur.
