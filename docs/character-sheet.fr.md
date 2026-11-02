# Fiche du chasseur — 0.1.16

La page Équipement du menu adopte une fiche RPG en deux colonnes : pièces et
leurs décorations/sigils à gauche, caractéristiques et talents à droite. Icônes
par classe d'arme et silhouette d'emplacement d'armure. Le menu peut être fermé
entièrement ; cette fiche n'ajoute aucun panneau au combat. Acquisition et rendu
restent séparés, lectures seulement lorsque la page est visible (500 ms).

## Champs observés

Le lecteur existant fournit, pour le joueur natif 0 seulement :
- défense totale : moteur + DC6BEF8 (u16) ;
- attaque brute du personnage : DC6BEFA (u16) ;
- attaque de base de l'arme : E7FE4F0 (u16) ;
- résistances : DC6C360, cinq float32 (lecteur de groupe déjà réutilisé) ;
- talents actifs : DC6C31C, 19 identifiants u16 ;
- talents automatiques : DC6C346 (jambes), 34A (tête), 34C (torse), 34E
  (bras), 350 (taille), 352 (arme), avec le même préfixe DC6C ;
- talents Zénith : DCD1DC8, sept identifiants u16.

Chaque bloc est protégé et relu. Un champ manquant, partiel ou changeant est
masqué sans fabriquer de zéro. Le contexte, le joueur local et le bloc équipé
sont revalidés après l'acquisition complète. La signature exacte est vérifiée
avant les lectures. Défense/attaque natives nulles ou sentinelles sont masquées.
Les résistances exigent une défense positive et des floats finis et bornés.

L'attaque personnage convertit l'attaque brute observée dans l'unité de sa
classe, selon GetMultFromWeaponType du lecteur d'origine. Multiplicateurs :
GS/LS 4,8 ; SnS/DB 1,4 ; Hammer/HH 5,2 ; SAF/MS 5,4 ; Lance/GL 2,3 ;
HBG/LBG/Bow 1,2 ; Tonfa 1,8. Conversion entière tronquée, sans bonus calculé,
sans reconstruction depuis les décorations/talents. Classe/attaque inconnue :
aucun total de remplacement. L'attaque de l'arme reste distincte.

## Vérification ponctuelle autorisée

Relevé en lecture seule sur le client déjà ouvert, le 2 novembre 2026 : défense
2600, attaque brute 1006, attaque d'arme 1423, résistances 4/19/42/35/26.
La capture de la fiche personnage confirme défense/résistances et attaque 2313
(1006 × 23 / 10 tronqué) ; la capture de l'arme confirme son attaque 1423.
Les onze talents actifs lus correspondent à la capture, dont Fortification+2.
Le libellé Rain de l'identifiant 499 est Crit Conversion, alors que l'ancien
catalogue dit Flash Conversion : alias de présentation limité à cet identifiant.
Les talents Zénith ont été lus mais pas confirmés par une capture de leur page.

Les champs de combat PV (E7FE178) et endurance (DC6BF4C) renvoient zéro en ville
malgré la fiche montrant 100/100. Ils ne sont donc pas lus/affichés hors quête.
Aucun remplacement par 100. En quête, ces anciens champs restent à confronter
à la fiche réelle ; ils ne fournissent aucun maximum inventé.

## Apparence, niveaux et points

Recherche locale dans les lecteurs, ressources et tables EZlion : aucun rendu
complet de l'arme/armure équipée ni table de points par pièce et niveau dans
les composants réutilisables. Aucun modèle extrait du jeu ni nouvelle dépendance
3D. Les 14 icônes blanches des classes d'armes viennent des ressources de l'ancien
projet ; les silhouettes des cinq pièces et du cuff sont des vecteurs locaux.
Un badge Z/ZF/ZY/ZP est affiché uniquement quand ce token exact figure dans
le nom connu de la pièce ; ce badge ne prouve aucun niveau d'amélioration.

La palette de rareté de l'ancien projet existe dans docs/palette.md, mais aucun
lecteur fiable du niveau/rareté de chaque pièce n'a été identifié. Les icônes
restent neutres ; aucune couleur par catégorie, par nom de monstre ou par niveau
supposé. Les points de talents par pièce dépendent notamment de l'amélioration :
ils ne sont pas calculés à partir des seuls noms/décorations et restent absents,
ainsi que les niveaux d'armure. Les sommes de points non validées restent absentes.

## Catalogues et reproduction

Ajout des tables statiques SkillArmor (535 entrées) et SkillZenith (53) à
LegacyGear.json.gz, licence EZlion MIT conservée dans LICENSE.md. Source DLL
identique à la version 0.1.15 (voir equipment.fr.md). Exporteur hors ligne :
tools/RainCatalogExport, arguments EZlion.dll puis nouveau chemin .json.gz ;
il refuse d'écraser le fichier de destination et n'ouvre aucun processus.
La reproduction a donné le même SHA256 que le catalogue embarqué :
79717005936033207F2CBF20D6A1B6323FF4FFEC6CDE8B0ACF259B0E1EBA1D33.

La fiche WPF est compilée, pas lancée : rendu interactif restant à vérifier sur
une demande explicite. Aucun test permanent de compatibilité Rain n'est déduit
du relevé court. L'ancien projet et ses données sont conservés.
