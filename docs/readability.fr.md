# Lisibilité — version 0.1.5

Le style implicite de `TextBlock` définissait une couleur claire fixe. Cette
valeur pouvait remplacer la couleur sombre prévue pour le contenu d'un bouton
clair. Le sélecteur de fréquence et les autres contrôles mélangeaient également
le thème de l'application et les modèles natifs de Windows.

La palette est maintenant centralisée dans `Themes/Readable.xaml` : fonds
bleu-gris sombres, textes clairs, accent bleu clair avec encre sombre. Les styles
des boutons, listes, cases et curseurs définissent leurs propres états visibles.
Les textes de contenu héritent de la couleur du contrôle qui les porte.

Le réglage d'opacité du HUD n'atténue plus les lettres. Il ne modifie que les
fonds des panneaux, entre 80 et 100 %. Les anciennes valeurs inférieures sont
bornées à 80 % lors du chargement des paramètres de cette nouvelle application.
Les fichiers du projet historique ne sont pas modifiés. Les textes du graphique
et les couleurs des joueurs utilisent cette même palette. Les légendes des
nombres flottants disposent aussi d'un contour noir ; leur fondu de sortie reste
volontairement animé.

Quinze tests calculent le contraste des couleurs réellement déclarées dans le
dictionnaire XAML : textes sur états normal/survol/sélection, bouton accentué
et textes/couleurs de joueurs sur le HUD à son opacité minimale, composé sur
une scène blanche. Le seuil choisi est 4,5:1, inspiré du
[critère de contraste du W3C](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html).
Ces calculs ne constituent pas une certification de toute l'interface : le
rendu, les animations, le lissage, les réglages d'écran et le contexte réel
doivent aussi être considérés.

Les styles ne changent aucun lecteur mémoire et n'établissent aucune connexion
automatique au jeu. La version est archivée sans écraser les précédentes.
