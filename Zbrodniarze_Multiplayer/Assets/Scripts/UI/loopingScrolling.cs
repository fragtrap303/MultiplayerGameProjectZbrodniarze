
using UnityEngine;
using UnityEngine.UI;

public class loopingScrolling : MonoBehaviour
{
    public RawImage image;
    public RawImage image2;
    public Vector2 speed = new Vector2(0.1f, 0f);

    void Update()
    {
        Rect r = image.uvRect;
        r.position += speed * Time.deltaTime;
        image.uvRect = r;

        if (image2 != null);
        {
            Rect r2 = image2.uvRect;
            r2.position += speed * Time.deltaTime;
            image2.uvRect = r2;
        }
    }
}