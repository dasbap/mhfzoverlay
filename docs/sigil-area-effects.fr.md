# Sigils de zone — 0.1.18

Le signalement utilisateur concerne le sigil Oath : stun, status, all res +6.
Le catalogue historique EZlion s'arrête à l'entrée 125, intitulée « All Zenith
AOEs ». Les identifiants 126 à 131 étaient donc filtrés comme inconnus et un
sigil constitué uniquement de ces effets disparaissait du menu Équipement.

GearCatalog complète les identifiants 125 à 131 avec les effets de zone :
attaque, élément, affinité, statut, étourdissement, soin, toutes résistances.
La correspondance provient de l'énumération SigilSkill du projet de documentation
de formats Monster-Hunter-Frontier-Patterns, figée au commit
3b153724f4d382d5bfb875a827e85b26b40083c9 :
https://github.com/var-username/Monster-Hunter-Frontier-Patterns/blob/3b153724f4d382d5bfb875a827e85b26b40083c9/patterns/mhfdat/sigil.hexpat

Le menu existant affiche les noms des effets et leurs valeurs lues. Il ne
reconstitue pas le nom de recette « Oath », ni les effets d'un sigil absent.
Les points ne sont pas ajoutés aux statistiques du personnage : l'activation,
la portée et les bénéficiaires d'un effet de zone ne sont pas validés.
La ressource EZlion originale et ses autres noms restent inchangés.

Aucun nouvel offset, scan ou accès mémoire n'est ajouté. Les signatures,
emplacements, contrôles de lecture complète, double lecture et limites des
valeurs sont conservés. Les formats de fichier de la documentation ne sont
pas utilisés comme disposition de mémoire du processus.

Tests sur mémoire simulée : sept effets avec deux décorations et un emplacement
libre, trois effets Oath aux valeurs indépendantes, coexistence avec un sigil
ordinaire, disparition des données, identifiant inconnu, valeur non prise en
charge et lecture partielle. Les valeurs stun/statut du test sont fictives ;
elles ne constituent pas un relevé du personnage.

La correspondance des identifiants reste à confirmer sur Rain en direct lors
d'un test explicitement demandé. Ce correctif ne prouve pas que Rain accepte
un overlay permanent et ne change aucun mécanisme de protection.
