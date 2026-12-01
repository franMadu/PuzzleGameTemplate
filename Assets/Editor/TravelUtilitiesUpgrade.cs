using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
public static class TravelUtilitiesUpgrade
{
    [MenuItem("Tools/One Hand Puzzle/Integrate Main Menu Utilities")]
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PuzzleMenu>(true)).Single();
        var main=((RectTransform)new SerializedObject(menu).FindProperty("mainScreen").objectReferenceValue).Find("Content");
        Apply(main);EditorSceneManager.SaveScene(scene);
    }
    public static void Apply(Transform main)
    {
        var wallet=main.Find("Wallet");var settings=main.Find("Settings");
        Place(wallet,.755f,.895f,.885f,.975f);Place(settings,.900f,.895f,.985f,.975f);
        wallet.localEulerAngles=new Vector3(0,0,-2);settings.localEulerAngles=new Vector3(0,0,2);
        foreach(var node in new[]{wallet,settings})
        {
            foreach(var effect in node.GetComponents<SummerPanelEffect>())Object.DestroyImmediate(effect);
            foreach(var effect in node.GetComponents<Shadow>())Object.DestroyImmediate(effect);
            var image=node.GetComponent<Image>();image.color=Color.white;image.sprite=null;
            image.raycastTarget=node==settings;
            var tag=node.GetComponent<TravelUtilityTagEffect>()??node.gameObject.AddComponent<TravelUtilityTagEffect>();tag.Sage=node==settings;
        }
        var font=main.Find("Story Card/Location").GetComponent<Text>().font;
        var star=wallet.GetComponentInChildren<PuzzleStarsGraphic>(true);
        Place(star.transform,.08f,.17f,.30f,.70f);star.color=new Color32(190,125,73,255);star.raycastTarget=false;
        var amount=wallet.Find("Amount").GetComponent<Text>();Place(amount.transform,.35f,.08f,.93f,.61f);
        amount.color=new Color32(100,74,78,255);amount.fontSize=25;amount.alignment=TextAnchor.MiddleLeft;
        amount.resizeTextForBestFit=true;amount.resizeTextMinSize=14;amount.resizeTextMaxSize=25;
        Label(wallet,"Travel Label","ESTRELLAS",font,12,.35f,.56f,.95f,.84f);
        var gear=settings.GetComponentInChildren<SettingsGearGraphic>(true);gear.Illustrated=true;
        Place(gear.transform,.08f,.20f,.32f,.66f);gear.color=new Color32(110,102,110,255);gear.raycastTarget=false;
        foreach(var old in settings.GetComponentsInChildren<Text>(true))old.gameObject.SetActive(false);
        Label(settings,"Travel Label","Ajustes",font,18,.36f,.13f,.95f,.74f);
        var button=settings.GetComponent<Button>();var colors=button.colors;
        colors.normalColor=colors.selectedColor=Color.white;colors.highlightedColor=new Color(1,.98f,.91f);
        colors.pressedColor=new Color(.85f,.90f,.82f);button.colors=colors;
    }
    static void Label(Transform parent,string name,string value,Font font,int size,float x0,float y0,float x1,float y1)
    {
        var node=parent.Find(name);
        if(node==null){node=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text)).transform;node.gameObject.layer=parent.gameObject.layer;node.SetParent(parent,false);}
        node.gameObject.SetActive(true);Place(node,x0,y0,x1,y1);
        var text=node.GetComponent<Text>();text.text=value;text.font=font;text.fontSize=size;text.fontStyle=FontStyle.Bold;
        text.color=new Color32(100,80,88,255);text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;
        text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=size;
    }
    static void Place(Transform node,float x0,float y0,float x1,float y1)
    {
        var r=(RectTransform)node;r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;
    }
}
