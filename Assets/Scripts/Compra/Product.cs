using UnityEngine;

public class Product : MonoBehaviour
{
    [SerializeField] private string productName = "Producto";
    [SerializeField, Min(0f)] private float unitPrice = 10f;
    [Tooltip("Descuento (%) que se obtiene si se gana el minijuego. 0 = sin descuento")]
    [SerializeField, Range(0f, 100f)] private float discountPercent = 0f;

    public string ProductName => productName;
    public float UnitPrice => unitPrice;
    public float DiscountPercent => discountPercent;
}