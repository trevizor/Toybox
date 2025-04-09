using System.Collections.Generic;
using UnityEngine;


public enum Direction
{
    N = 0,
    NE = 1,
    E = 2,
    SE = 3,
    S = 4,
    SW = 5,
    W = 6,
    NW = 7,
    U = 8,
    UN = 9,
    UNE = 10,
    UE = 11,
    USE = 12,
    US = 13,
    USW = 14,
    UW = 15,
    UNW = 16,
    D = 17,
    DN = 18,
    DNE = 19,
    DE = 20,
    DSE = 21,
    DS = 22,
    DSW = 23,
    DW = 24,
    DNW = 25,
}

public class Globals : MonoBehaviour
{
    static Globals mInstance;
    public static Globals Instance
    {
        get
        {
            if (mInstance == null)
            {
                mInstance = GameObject.FindFirstObjectByType<Globals>();
                if (mInstance == null)
                {
                    GameObject go = Resources.Load("Managers/Globals") as GameObject;
                    go = GameObject.Instantiate(go);
                    mInstance = GameObject.FindFirstObjectByType<Globals>();
                    mInstance.Start();
                }
            }
            return mInstance;
        }
    }

    [HideInInspector]
    public Vector3Int[] directions;
    [HideInInspector]
    public Vector2Int[] directions2D;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (Globals.Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        SetupGlobals();
    }

    void SetupGlobals()
    {
        //Setups globals

        directions = new Vector3Int[System.Enum.GetValues(typeof(Direction)).Length];
        directions[(int)Direction.N] = new Vector3Int(0, 0, -1);
        directions[(int)Direction.NE] = new Vector3Int(1, 0, -1);
        directions[(int)Direction.E] = new Vector3Int(1, 0, 0);
        directions[(int)Direction.SE] = new Vector3Int(1, 0, 1);
        directions[(int)Direction.S] = new Vector3Int(0, 0, 1);
        directions[(int)Direction.SW] = new Vector3Int(-1, 0, 1);
        directions[(int)Direction.W] = new Vector3Int(-1, 0, 0);
        directions[(int)Direction.NW] = new Vector3Int(-1, 0, -1);
        directions[(int)Direction.U] = new Vector3Int(0, 1, 0);
        directions[(int)Direction.UN] = new Vector3Int(0, 1, -1);
        directions[(int)Direction.UNE] = new Vector3Int(1, 1, -1);
        directions[(int)Direction.UE] = new Vector3Int(1, 1, 0);
        directions[(int)Direction.USE] = new Vector3Int(1, 1, 1);
        directions[(int)Direction.US] = new Vector3Int(0, 1, 1);
        directions[(int)Direction.USW] = new Vector3Int(-1, 1, 1);
        directions[(int)Direction.UW] = new Vector3Int(-1, 1, 0);
        directions[(int)Direction.UNW] = new Vector3Int(-1, 1, -1);
        directions[(int)Direction.D] = new Vector3Int(0, -1, 0);
        directions[(int)Direction.DN] = new Vector3Int(0, -1, -1);
        directions[(int)Direction.DNE] = new Vector3Int(1, -1, -1);
        directions[(int)Direction.DE] = new Vector3Int(1, -1, 0);
        directions[(int)Direction.DSE] = new Vector3Int(1, -1, 1);
        directions[(int)Direction.DS] = new Vector3Int(0, -1, 1);
        directions[(int)Direction.DSW] = new Vector3Int(-1, -1, 1);
        directions[(int)Direction.DW] = new Vector3Int(-1, -1, 0);
        directions[(int)Direction.DNW] = new Vector3Int(-1, -1, -1);


        directions2D = new Vector2Int[8];
        directions2D[(int)Direction.N] = new Vector2Int(0, -1);
        directions2D[(int)Direction.NE] = new Vector2Int(1, -1);
        directions2D[(int)Direction.E] = new Vector2Int(1, 0);
        directions2D[(int)Direction.SE] = new Vector2Int(1, 1);
        directions2D[(int)Direction.S] = new Vector2Int(0, 1);
        directions2D[(int)Direction.SW] = new Vector2Int(-1, 1);
        directions2D[(int)Direction.W] = new Vector2Int(-1, 0);
        directions2D[(int)Direction.NW] = new Vector2Int(-1, -1);

    }

    public static Texture2D RotateTexture(Texture2D originalTexture, int amount)
    {
        int amountRotated = 1;
        Texture2D newTexture = RotateTexture(originalTexture, true);
        amount--;
        while (amount > 0)
        {
            newTexture = RotateTexture(newTexture, true);
            amount--;
            amountRotated++;
        }
        Debug.Log("Rotated: " + amountRotated);
        return newTexture;
    }

    public static Texture2D RotateTexture(Texture2D originalTexture, bool clockwise)
    {
        Color32[] original = originalTexture.GetPixels32();
        Color32[] rotated = new Color32[original.Length];
        int w = originalTexture.width;
        int h = originalTexture.height;

        int iRotated, iOriginal;

        for (int j = 0; j < h; ++j)
        {
            for (int i = 0; i < w; ++i)
            {
                iRotated = (i + 1) * h - j - 1;
                iOriginal = clockwise ? original.Length - 1 - (j * w + i) : j * w + i;
                rotated[iRotated] = original[iOriginal];
            }
        }

        Texture2D rotatedTexture = new Texture2D(h, w);
        rotatedTexture.SetPixels32(rotated);
        rotatedTexture.Apply(false, false);
        return rotatedTexture;
    }

    public static Texture2D DuplicateTexture(Texture2D source)
    {
        RenderTexture renderTex = RenderTexture.GetTemporary(
                    source.width,
                    source.height,
                    0,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Default);

        Graphics.Blit(source, renderTex);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = renderTex;
        Texture2D readableText = new Texture2D(source.width, source.height, TextureFormat.ARGB32, false);
        readableText.ignoreMipmapLimit = source.ignoreMipmapLimit;
        readableText.filterMode = source.filterMode;
        readableText.wrapMode = source.wrapMode;
        readableText.name = source.name;
        readableText.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        readableText.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(renderTex);
        return readableText;
    }

}
