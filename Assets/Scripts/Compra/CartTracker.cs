using TMPro;
using UnityEngine;

public class CartTracker : MonoBehaviour
{
    [Tooltip("La DropZone del carrito")]
    [SerializeField] private DropZone cartZone;
    [Tooltip("Opcional: texto en pantalla con la cantidad y el total")]
    [SerializeField] private TMP_Text hudText;
    [SerializeField] private string currency = "$";

    private void Awake()
    {
        // Empieza una compra nueva cada vez que se carga la tienda
        ShoppingData.Clear();
        ShoppingData.Currency = currency;

        if (cartZone == null)
        {
            Debug.LogError("CartTracker: asigna la DropZone del carrito.", this);
            return;
        }

        // Se conecta por código: no hace falta configurar el evento en el Inspector
        cartZone.onObjectPlaced.AddListener(OnObjectPlaced);
        UpdateHud();
    }

    private void OnDestroy()
    {
        if (cartZone != null) cartZone.onObjectPlaced.RemoveListener(OnObjectPlaced);
    }

    private void OnObjectPlaced(Draggable placed)
    {
        Product product = placed.GetComponentInParent<Product>();
        if (product == null)
        {
            Debug.LogWarning("CartTracker: '" + placed.name + "' no tiene el componente Product.", placed);
            return;
        }

        if (product.DiscountPercent > 0f && string.IsNullOrEmpty(product.MinigameScene))
            Debug.LogWarning("CartTracker: '" + product.ProductName + "' tiene descuento pero no tiene " +
                             "escena de minijuego; no se ofrecerá ese descuento.", product);

        ShoppingData.Add(product.ProductName, product.UnitPrice, product.DiscountPercent, product.MinigameScene);
        UpdateHud();
    }

    private void UpdateHud()
    {
        if (hudText == null) return;
        hudText.text = "Carrito: " + ShoppingData.TotalItems + " producto(s)\n" +
                       "Total: " + ShoppingData.Money(ShoppingData.Subtotal);
    }
}