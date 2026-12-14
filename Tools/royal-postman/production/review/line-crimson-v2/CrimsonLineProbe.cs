using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RoyalAves.Effects;
using RoyalAves.Meta;
using SweetSugar.Scripts.Items;
using System.IO;
using System.Reflection;

public static class CrimsonLineProbe
{
    const string Flag = "Logs/crimson-line-check.request";
    const string Result = "Logs/crimson-line-check.result";
    [InitializeOnLoadMethod]
    static void Schedule()
    {
        if (File.Exists(Flag)) EditorApplication.delayCall += Run;
    }
    static void Check(bool ok, string label)
    {
        if (!ok) throw new System.Exception(label);
    }
    static void Run()
    {
        if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) {EditorApplication.delayCall += Run;return;}
        if (File.Exists(Result) && File.GetLastWriteTimeUtc(Result) > File.GetLastWriteTimeUtc(Flag)) return;
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            Check(LineV2Entry.TryGetArt(out var icons, out _) && icons[0] == CrimsonLine.Icon(false), "shop " + icons?[0]?.texture?.name + " vs " + CrimsonLine.Icon(false)?.texture?.name);
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var update = typeof(LineV2Orientation).GetMethod("Apply", instance);
            var age = typeof(LineV2Orientation).GetField("elapsed", instance);
            foreach (var type in new[]{ItemsTypes.HORIZONTAL_STRIPED,ItemsTypes.VERTICAL_STRIPED,ItemsTypes.CROSS_X})
            {
                string path="Items/"+type;
                var template=Resources.Load<GameObject>(path);
                var item=((GameObject)PrefabUtility.InstantiatePrefab(template,scene)).GetComponent<ItemStriped>();
                Check(item && item.currentType == type, path);
                if(type == ItemsTypes.CROSS_X)
                {
                    Check(!LineV2Visual.Uses(item), "Cross-X");
                    item.gameObject.SetActive(false);
                    continue;
                }
                var horizontal = type==ItemsTypes.HORIZONTAL_STRIPED;
                Check(CampaignElementIntroductions.Icon(path)==CrimsonLine.Icon(horizontal), "intro");
                LineV2Visual.Attach(item);
                var sr=item.GetSpriteRenderer();
                var driver=sr.GetComponent<LineV2Orientation>();
                Check(driver && sr.sprite==CrimsonLine.Frame(horizontal,0) && sr.transform.localRotation==Quaternion.identity, "attach");
                var atlas=sr.sprite.texture;
                Check(atlas.name==(horizontal?"atlas-nucleo-H":"atlas-nucleo-V") && atlas.width==2048 && atlas.height==2048,atlas.name+" "+atlas.width);
                var unique=new System.Collections.Generic.HashSet<Sprite>();
                for(int i=0;i<64;i++)
                {
                    age.SetValue(driver,(i+.125f)/30f);
                    sr.sprite=null;
                    update.Invoke(driver,null);
                    Check(sr.sprite && sr.sprite.texture==atlas && unique.Add(sr.sprite),"frame "+i);
                    Check(sr.sprite.rect==new Rect((i%8)*256,(7-i/8)*256,256,256),"rect "+i);
                }
                Check(CrimsonLine.Frame(horizontal,CrimsonLine.Duration)==CrimsonLine.Frame(horizontal,0),"wrap");
                item.gameObject.SetActive(false);
                item.gameObject.SetActive(true);
                LineV2Visual.Attach(item);
                Check(sr.sprite==CrimsonLine.Frame(horizontal,0),"reuse");
                item.currentType=horizontal?ItemsTypes.VERTICAL_STRIPED:ItemsTypes.HORIZONTAL_STRIPED;
                update.Invoke(driver,null);
                Check(sr.sprite==CrimsonLine.Frame(!horizontal,0),"axis");
                item.currentType=type;
                age.SetValue(driver,.10f);
                update.Invoke(driver,null);
                item.transform.position=Vector3.right*(horizontal?-.9f:.9f);
                sr.enabled=true;
                sr.color=Color.white;
            }
            var head=PowerUpVfxPlayer.PieceLineHead();
            Check(head && head.texture==CrimsonLine.Icon(true).texture && head.rect.xMin==head.texture.width*.5f && head.pivot.x==0,"shot");
            File.WriteAllText(Result,"PASS | 2 production prefabs, 128 frames, wrap, reset, direction switch, Cross-X exclusion, HUD, intros, head");
            var obj=EditorUtility.CreateGameObjectWithHideFlags("Crimson test",HideFlags.HideAndDontSave,typeof(Camera));
            SceneManager.MoveGameObjectToScene(obj,scene);
            var camera=obj.GetComponent<Camera>();
            camera.scene=scene;
            camera.orthographic=true;
            camera.orthographicSize=.95f;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.68f,.79f,.91f);
            camera.transform.position=new Vector3(0,0,-10);
            var rt=RenderTexture.GetTemporary(1000,500,24);
            var old=RenderTexture.active;
            var capture=new Texture2D(1000,500,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                capture.ReadPixels(new Rect(0,0,1000,500),0,0);
                capture.Apply();
                File.WriteAllBytes("Logs/crimson-pair.png",capture.EncodeToPNG());
                File.AppendAllText(Result," | camera rendered");
            }
            finally
            {
                camera.targetTexture=null;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(capture);
            }
        }
        catch(System.Exception ex){File.WriteAllText(Result," FAIL "+ex);}
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
}
