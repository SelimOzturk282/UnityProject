using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Kamera Ayarları")]
    public Vector3 focusPoint = new Vector3(6f, 0f, 6f); // Etrafında döndüğümüz odak noktası (Pivot)

    [Header("Hız Ayarları")]
    public float rotationSpeed = 100f;
    public float zoomSpeed = 20f;
    public float panSpeed = 15f; // WASD ile kayma hızı

    [Header("Yakınlaştırma Sınırları")]
    public float minZoomDistance = 3f;
    public float maxZoomDistance = 25f;

    private void Update()
    {
        if (Mouse.current == null || Keyboard.current == null) return;

        HandleRotation();
        HandleZoom();
        HandlePan();
    }

    private void HandleRotation()
    {
        float rotInput = 0f;

        // Q ve E ile döndürme
        if (Keyboard.current.qKey.isPressed) rotInput = 1f;
        if (Keyboard.current.eKey.isPressed) rotInput = -1f;

        // Veya Fare Orta Tuş (Scroll'a basılı tutarak) sağ sol
        if (Mouse.current.middleButton.isPressed)
        {
            rotInput = Mouse.current.delta.x.ReadValue() * 0.1f;
        }

        if (Mathf.Abs(rotInput) > 0.01f)
        {
            // focusPoint etrafında kamerayı döndür
            transform.RotateAround(focusPoint, Vector3.up, rotInput * rotationSpeed * Time.deltaTime);
        }
    }

    private void HandleZoom()
    {
        float scrollAmount = Mouse.current.scroll.y.ReadValue();

        if (Mathf.Abs(scrollAmount) > 0.01f)
        {
            Vector3 direction = (focusPoint - transform.position).normalized;
            float currentDistance = Vector3.Distance(transform.position, focusPoint);

            float moveStep = (scrollAmount > 0 ? 1f : -1f) * zoomSpeed * Time.deltaTime;

            if ((moveStep > 0 && currentDistance > minZoomDistance) ||
                (moveStep < 0 && currentDistance < maxZoomDistance))
            {
                transform.position += direction * moveStep;
            }
        }
    }

    private void HandlePan()
    {
        Vector3 panInput = Vector3.zero;

        // WASD veya Yön Tuşları ile kaydırma
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) panInput.z += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) panInput.z -= 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) panInput.x -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) panInput.x += 1f;

        if (panInput != Vector3.zero)
        {
            panInput.Normalize();

            // Kameranın o an baktığı yöne göre İleri ve Sağ vektörlerini bul (Yüksekliği yoksayıyoruz)
            Vector3 forward = transform.forward;
            forward.y = 0;
            forward.Normalize();

            Vector3 right = transform.right;
            right.y = 0;
            right.Normalize();

            // Gerçek hareket vektörü
            Vector3 moveDir = (forward * panInput.z + right * panInput.x) * panSpeed * Time.deltaTime;

            // ÇOK ÖNEMLİ: Hem kamerayı hem de odak noktasını (Pivot) beraber kaydır!
            transform.position += moveDir;
            focusPoint += moveDir;
        }
    }
}