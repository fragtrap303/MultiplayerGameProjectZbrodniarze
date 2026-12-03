using UnityEngine;
using UnityEngine.UI;

public class ButtonColor : MonoBehaviour
{

    [SerializeField] private Button button;

   public void ReadyColorChange()
    {
        button.image.color = Color.green;
    }
}
