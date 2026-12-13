using System.Collections.Generic;
using System.Globalization;
using System.Text;

public class CartLine
{
    public string name;
    public float unitPrice;
    public float discountPercent;   // descuento que se obtiene si se gana el minijuego
    public string minigameScene;    // minijuego propio de este producto
    public int quantity;

    public bool played;             // ya se jugó el minijuego de este producto
    public bool discountApplied;    // se ganó el descuento

    public float Subtotal => unitPrice * quantity;
    public float DiscountAmount => discountApplied ? Subtotal * discountPercent / 100f : 0f;
    public float Total => Subtotal - DiscountAmount;

    public bool IsPending => !played && discountPercent > 0f && !string.IsNullOrEmpty(minigameScene);
}

public static class ShoppingData
{
    public static string Currency = "$";

    public static readonly List<CartLine> Lines = new();

    public static CartLine OfferedLine { get; private set; }

    // Resultado del último minijuego, para que el cajero lo comente al volver.
    public static CartLine LastResultLine { get; private set; }
    public static bool LastResultWon { get; private set; }
    public static bool HasLastResult => LastResultLine != null;

    public static void Clear()
    {
        Lines.Clear();
        OfferedLine = null;
        LastResultLine = null;
        LastResultWon = false;
    }

    // Agrega un producto. Los productos con el mismo nombre se agrupan en una sola línea.
    public static void Add(string name, float unitPrice, float discountPercent, string minigameScene = "")
    {
        foreach (var l in Lines)
        {
            if (l.name == name)
            {
                l.quantity++;
                return;
            }
        }
        Lines.Add(new CartLine
        {
            name = name,
            unitPrice = unitPrice,
            discountPercent = discountPercent,
            minigameScene = minigameScene,
            quantity = 1
        });
    }

    public static void OfferDiscount(CartLine line) => OfferedLine = line;

    public static void ClearLastResult()
    {
        LastResultLine = null;
        LastResultWon = false;
    }

    // Guarda el resultado del minijuego en curso. Si se ganó, aplica el descuento de ese producto.
    public static void SetMinigameResult(bool won)
    {
        if (OfferedLine == null) return;   // no hay minijuego en curso (evita contar dos veces)

        OfferedLine.played = true;
        OfferedLine.discountApplied = won;

        LastResultLine = OfferedLine;
        LastResultWon = won;
        OfferedLine = null;
    }

    public static int TotalItems
    {
        get { int n = 0; foreach (var l in Lines) n += l.quantity; return n; }
    }

    public static float Subtotal
    {
        get { float s = 0f; foreach (var l in Lines) s += l.Subtotal; return s; }
    }

    public static float TotalDiscount
    {
        get { float d = 0f; foreach (var l in Lines) d += l.DiscountAmount; return d; }
    }

    public static float Total => Subtotal - TotalDiscount;

    // El siguiente producto con descuento pendiente de jugar (en el orden en que se agregaron).
    public static CartLine FindNextPending()
    {
        foreach (var l in Lines)
            if (l.IsPending) return l;
        return null;
    }

    public static string Money(float value) =>
        Currency + value.ToString("F2", CultureInfo.InvariantCulture);

    public static string BuildReceipt()
    {
        var sb = new StringBuilder();
        foreach (var l in Lines)
        {
            sb.Append(l.quantity).Append(" x ").Append(l.name)
              .Append("  -  ").Append(Money(l.Subtotal));
            if (l.discountApplied)
                sb.Append("\n(-").Append(l.discountPercent.ToString("0.##", CultureInfo.InvariantCulture))
                  .Append("% = ").Append(Money(l.Total)).Append(')');
            sb.Append('\n');
        }

        sb.Append('\n').Append("Subtotal: ").Append(Money(Subtotal));
        if (TotalDiscount > 0f) sb.Append('\n').Append("Descuento: -").Append(Money(TotalDiscount));
        sb.Append('\n').Append("TOTAL: ").Append(Money(Total));
        return sb.ToString();
    }
}