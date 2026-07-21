using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace BabahWork.Dialogue
{
    public class HoverColorChanger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Color hoverColor = Color.yellow;

        private TextMeshProUGUI _text;
        private Image _image;
        private Color _normalTextColor;
        private Color _normalImageColor;

        public void Setup(TextMeshProUGUI text, Image image)
        {
            _text = text;
            _image = image;
            _normalTextColor = text != null ? text.color : Color.white;
            _normalImageColor = image != null ? image.color : Color.white;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_text != null) _text.color = hoverColor;
            if (_image != null) _image.color = hoverColor;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_text != null) _text.color = _normalTextColor;
            if (_image != null) _image.color = _normalImageColor;
        }
    }
}
