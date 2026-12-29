using System;
using System.Collections;
using UnityEngine;
using SweetSugar.Scripts.Items;

namespace RoyalAves.Effects
{
    // Bomba + Cross-X, logo depois do redemoinho da junção: os dois dão um estalo de tamanho e somem, e a explosão sai
    // em seguida (antes um entrava no outro e a bomba crescia devagar, com o pavio da arte antiga queimando).
    public sealed class DynamiteCombinationCharge : IDisposable
    {
        readonly SpriteRenderer[] views;
        readonly Vector3[] scales,positions;
        readonly int[] orders,layers;
        readonly Item[] items;
        readonly bool[] animators;
        DynamiteFuseEffect fuse;
        const float Seconds=.07f;
        public DynamiteCombinationCharge(Item package,Item partner)
        {
            items=new[]{package,partner};views=new[]{package.GetSpriteRenderer(),partner.GetSpriteRenderer()};
            scales=new Vector3[2];positions=new Vector3[2];orders=new int[2];layers=new int[2];animators=new bool[2];
            for(int i=0;i<2;i++)
            {
                var v=views[i];scales[i]=v.transform.localScale;positions[i]=v.transform.position;
                orders[i]=v.sortingOrder;layers[i]=v.sortingLayerID;
                v.sortingLayerName=PowerUpEffectOrder.SortingLayer;v.sortingOrder=PowerUpEffectOrder.Value+8-i;
                if(items[i].anim!=null){animators[i]=items[i].anim.enabled;items[i].anim.enabled=false;}
                v.enabled=false;
            }
        }
        public IEnumerator Play()
        {
            // sem espera nem crescimento: os mísseis saem no mesmo quadro em que o giro termina
            foreach(var item in items)if(item!=null)item.HideSprites(true);
            if(fuse!=null){fuse.gameObject.SetActive(false);UnityEngine.Object.Destroy(fuse.gameObject);}
            yield break;
        }
        public void Dispose()
        {
            if(fuse!=null){fuse.gameObject.SetActive(false);UnityEngine.Object.Destroy(fuse.gameObject);}
            for(int i=0;i<2;i++)if(views[i]!=null)
            {
                views[i].transform.localScale=scales[i];views[i].transform.position=positions[i];
                views[i].sortingOrder=orders[i];views[i].sortingLayerID=layers[i];
                if(items[i]!=null && items[i].anim!=null)items[i].anim.enabled=animators[i];
            }
        }
    }
}
