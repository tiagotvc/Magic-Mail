using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using MagicMail.Ruby;
using Object = UnityEngine.Object;

public static class RubyTest
{
    const string Dir = "Assets/MagicMailRuby/";
    static Texture2D Import(string name)
    {
        string path = Dir + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = name=="Ruby" ? TextureImporterType.Sprite : TextureImporterType.Default;
        importer.spriteImportMode = name=="Ruby" ? SpriteImportMode.Single : SpriteImportMode.None;
        importer.spritePixelsPerUnit=256;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType=SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.sRGBTexture = name!="Tube";
        importer.alphaIsTransparency = name!="Tube";
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static void Run()
    {
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".."));
        var output=Path.Combine(path,"render");
        Directory.CreateDirectory(output);
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Dir+"RubyGlass.shader");
        if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new Exception("Shader unsupported");
        Import("Ruby");
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Dir+"Ruby.png");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Ruby.mat");
        if (!material) {material=new Material(shader); AssetDatabase.CreateAsset(material,Dir+"Ruby.mat");}
        material.SetTexture("_Tube",Import("Tube"));
        material.SetTexture("_Button",Import("Button"));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        var obj=new GameObject("Bomba Rubi");
        var sr=obj.AddComponent<SpriteRenderer>();
        sr.sprite=sprite;
        sr.sharedMaterial=material;
        Debug.Log("Scene type "+typeof(RubyCapsule)+" in "+typeof(RubyCapsule).Assembly.FullName);
        var script=AssetDatabase.LoadAssetAtPath<MonoScript>(Dir+"RubyCapsule.cs");
        var capsule=obj.AddComponent<RubyCapsule>();
        Debug.Log("Script resolution " + script.GetClass()+" "+MonoScript.FromMonoBehaviour(capsule));
        if(script.GetClass()==null) throw new Exception("Unresolved MonoScript: "+script.name+" "+script.text.Substring(0,55));
        var prefab=PrefabUtility.SaveAsPrefabAsset(obj,Dir+"Bomba Rubi.prefab");
        Object.DestroyImmediate(obj);
        obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var ctrl=obj.GetComponent<RubyCapsule>();
        sr=obj.GetComponent<SpriteRenderer>();
        if(!ctrl || !sr.sprite || sr.sharedMaterial!=material)throw new Exception("prefab: "+ctrl+" "+sr.sprite+" "+sr.sharedMaterial);
        var cam=new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic=true;
        cam.orthographicSize=1;
        cam.transform.position=Vector3.back*4f;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color32(21,35,71,255);
        var target=new RenderTexture(512,512,24);
        cam.targetTexture=target;
        var tex=new Texture2D(512,512,TextureFormat.RGB24,false);
        var block=new MaterialPropertyBlock();
        for (int frame=0;frame<=120;frame++)
        {
            float t=frame/30f;
            if(frame==76) ctrl.Activate();
            if(frame==108) ctrl.Release();
            float press=frame<76?0:frame<104?(frame-76)/30f:Mathf.Max(0,(108-frame)*.025f);
            ctrl.Pose(press,t);
            sr.GetPropertyBlock(block);
            if(frame==79 && block.GetFloat("_Press")<.99f)throw new Exception("press");
            if(frame==108 && block.GetFloat("_Press")!=0f)throw new Exception("release");
            cam.Render();
            RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,512,512),0,0);
            tex.Apply();
            RenderTexture.active=null;
            if(frame==0 || frame==80)Debug.Log("Tube "+tex.GetPixel(256,200)+" button "+tex.GetPixel(256,470));
            File.WriteAllBytes(Path.Combine(output,"f"+frame.ToString("D3")+".png"),tex.EncodeToPNG());
        }
        ctrl.Activate();
        obj.SetActive(false);
        sr.GetPropertyBlock(block);
        if(block.GetFloat("_Press")!=0f)throw new Exception("pool");
        if(ShaderUtil.ShaderHasError(shader))throw new Exception("shader compile");
        string[] assets={Dir+"RubyCapsule.cs",Dir+"RubyGlass.shader",Dir+"RubyTube.cginc",Dir+"Ruby.mat",Dir+"Tube.png",Dir+"Button.png",Dir+"Ruby.png",Dir+"Bomba Rubi.prefab"};
        AssetDatabase.ExportPackage(assets,Path.Combine(path,"Bomba_Rubi.unitypackage"),ExportPackageOptions.Default);
        Debug.Log("RUBY TEST COMPLETE");
    }
}
