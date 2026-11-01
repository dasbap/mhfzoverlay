# HUD compact — 0.1.7

La capture utilisateur montrait quatre grandes fiches de groupe contenant des
résistances, le type et l'emplacement, puis un graphique vide. Cet affichage
occupait une grande partie du côté gauche, sans information de dégâts utile.

Le mode compact est activé par défaut, y compris pour les réglages des anciennes
versions qui ne possèdent pas encore ce champ :

- panneau groupe/DPS ramené de 490 à 320 px de large ;
- fiches remplacées par des lignes nom + dégâts/DPS attribués, toujours marqués
  comme estimés, dans un fond commun ;
- membres sans dégâts ou DPS utiles masqués ;
- résistances et mentions joueur/compagnon/emplacement retirées du HUD ;
- aucun panneau groupe compact ni graphique avant une perte de PV observée ;
- graphique ramené de 165 à 85 px de haut ; légendes répétées et texte explicatif
  masqués en mode compact ;
- widgets PV ramenés de 350 à 260 px, sans ligne « Perte observée 0 PV » ;
- positions enregistrées, nombres flottants et lecteurs mémoire conservés.

Un DPS nul après des dégâts déjà attribués reste une information valide ; il
n'est pas confondu avec une valeur individuelle inconnue. Le total observé peut
être affiché sans inventer une attribution à chaque membre. Les valeurs non finies
ou négatives ne sont pas affichées. Le menu Affichage offre un retour explicite
à la présentation plus large, sans réintroduire les résistances.

Huit tests de la politique d'affichage couvrent le cas exact de la capture :
groupe présent avec zéro dégât, total positif mais attribution inconnue, DPS récent
nul avec historique connu, options désactivées, absence de données, taux invalides
et choix explicite du mode plus large. La suite complète et le build sont
exécutés avant archivage. Aucun redémarrage automatique de l'instance en combat.
