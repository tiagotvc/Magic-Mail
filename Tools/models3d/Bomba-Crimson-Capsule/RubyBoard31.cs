using UnityEngine;
using UnityEditor;
using RoyalAves.Effects;
using System.IO;
using System;
using Object = UnityEngine.Object;

public static class RubyBoard31
{
    static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }

    public static void Run()
    {
        var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Tilt31"));
        Directory.CreateDirectory(output);
        var pack=Resources.Load<GameObject>("Items/PACKAGE");
        var obj=Object.Instantiate(pack);
        obj.transform.position=Vector3.zero;
        var views=obj.GetComponentsInChildren<SpriteRenderer>();
        Check(views.Length==2,"two layers");
        var view=views[0];
        var mat=BombPress.RubyMaterial;
        Check(mat!=null && mat.shader.isSupported && !ShaderUtil.ShaderHasError(mat.shader),"shader");
        foreach (var sr in views)
        {
            Check(sr.sprite!=null && sr.sprite.texture.width==900 && sr.sprite.vertices.Length==4,"sprite");
            Check(sr.sharedMaterial==mat,"material");
            Check(TntBox.IsRest(sr.sprite),"identity");
        }
        Check(mat.GetTexture("_Button").width==1440 && mat.GetTexture("_Tube").width==900,"UV");
        BombPress.Bind(view);
        var extra=Object.Instantiate(obj);
        extra.transform.position=Vector3.right*5f;
        var other=extra.GetComponentInChildren<SpriteRenderer>();
        var cam=new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic=true;
        cam.orthographicSize=view.sprite.bounds.size.y*view.transform.localScale.y*.5f;
        cam.transform.position=Vector3.back*5f;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color32(23,39,77,255);
        var target=new RenderTexture(600,600,24);
        cam.targetTexture=target;
        var tex=new Texture2D(600,600,TextureFormat.RGB24,false);
        var block=new MaterialPropertyBlock();
        BombPress press=null;
        for(int frame=0;frame<=120;frame++)
        {
            if(frame==75) press=BombPress.Begin(view);
            if(frame==104) {press.End();press=null;}
            if(press!=null)press.Set((frame-75)/30f/(.3f*.38f));
            foreach(var sr in views)
            {
                sr.GetPropertyBlock(block);
                if(frame==79)Check(block.GetFloat("_Press")==1,"press");
                if(frame==104)Check(block.GetFloat("_Press")==0,"release");
                block.SetFloat("_Seconds",frame/30f);sr.SetPropertyBlock(block);
            }
            other.GetPropertyBlock(block);
            Check(block.GetFloat("_Press")==0,"independent material");
            cam.Render();
            RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,600,600),0,0);
            tex.Apply();
            RenderTexture.active=null;
            File.WriteAllBytes(Path.Combine(output,"f"+frame.ToString("D3")+".png"),tex.EncodeToPNG());
        }
        for(int n=0;n<4;n++)
        {
            press=BombPress.Begin(view);
            press.Set(n==0?.55f:1f);
            press.End();
            foreach(var sr in views)
            {
                sr.GetPropertyBlock(block);
                Check(block.GetFloat("_Press")==0 && block.GetFloat("_Charge")==0,"reset");
            }
        }
        Check(!ShaderUtil.ShaderHasError(mat.shader),"compiled");
        Debug.Log("RUBY31 PASS "+view.sprite.pixelsPerUnit+" "+view.sprite.pivot+" "+mat.shader.name);
    }
}
