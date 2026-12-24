# ASTRAL FORGE — Godot 4.8 / C#

Application de conception 3D de vaisseaux spatiaux, en cours de développement.

## Prérequis

- Godot **4.8 .NET** (édition C#, pas l'édition standard).
- SDK **.NET 10**.

## Ouvrir le projet

1. Extraire l'archive.
2. Lancer Godot 4.8 .NET.
3. Importer le fichier `project.godot` de ce dossier.
4. Laisser Godot restaurer et compiler le projet C#.
5. Lancer la scène principale avec F6 ou le bouton ▶.

## Gestion des fichiers

- **Nouveau** : créer une scène de départ.
- **Ouvrir** : charger un fichier de projet `.astral.json`.
- **Enregistrer** : sauvegarder le projet dans le fichier courant ; au premier enregistrement, choisir un emplacement.
- Raccourcis : Ctrl+O pour ouvrir et Ctrl+S pour enregistrer.

Note : les modifications de géométrie et de transformation sont sauvegardées dans le document. La confirmation avant de quitter avec des modifications non enregistrées et l'historique des modifications après rechargement restent à développer.

## Guide intégré

Dans l'éditeur, cliquer sur **Aide / Touches** dans la barre du haut ou appuyer sur **F1**.

Résumé des commandes :
- Clic gauche : sélectionner une pièce.
- Clic droit maintenu + déplacement : orbiter autour du modèle.
- Molette : zoom.
- Glisser une flèche du gizmo : déplacer la pièce sur l'axe correspondant.
- Rouge = X, vert = Y, bleu = Z.
- Accrochage 0,5 : déplacement par pas de 0,5.
- Bibliothèque à gauche : ajouter une primitive.
- Inspecteur à droite : modifier position, rotation, échelle et dimensions.
- Les boutons de la barre d'outils servent à dupliquer, supprimer, annuler, rétablir et réinitialiser la vue.

Raccourcis : F1 ouvre le guide, Ctrl+D duplique, Ctrl+Z annule, Ctrl+Y rétablit, Suppr supprime la sélection et Début/Home réinitialise la caméra. Les raccourcis d'édition sont ignorés pendant la saisie dans un champ de texte de l'inspecteur.

## État actuel

Cette version comprend un menu de démarrage et un éditeur 3D élémentaire : primitives, sélection, gizmo de déplacement, dimensions paramétriques, duplication, suppression et historique basique. Ce n'est pas encore un logiciel de CAO complet ni un simulateur spatial finalisé.

## Compiler

Depuis ce dossier :

```powershell
dotnet build .\\AstralForge.csproj --configuration Release
```
