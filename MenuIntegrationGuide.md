This is a mini-guide to help quickly connect your level to the level selector, and get the menus working

1) To connect your level to the level selector do the following:
Go to LevelSelectorScene
Select Level#Button (Under Canvas>Background>Button’s)
Find On Click () (Under Button in the Inspector)
Rename the variable from Level# to whatever your Scene is called
Go to File>Build Settings, and add your scene to the “Scenes in build” section (no need to hit the build button, just close out after)

2) Once you do that, please go to your Level Scene, and drag in the GameplayMenus prefab, and create an EventSystem within the Scene (If there isn’t one yet, under UI>EventSystem) At this point pause is already implemented.

3) To Implement the Death Menu or the Win Menu, within your scripts use:
public GameplayMenuManager menuManager;
menuManager.ShowDeathMenu(); //Use to call Death
menuManager.ShowWinMenu(); //Use to call Win


NOTE: For your scene under the WinMenu, go to NextLevelButton and name the blank space to the name of the next level’s scene. (If left blank it takes you back to the menu selector) 
