using System.Collections.Generic;
using System.Globalization;
using System.Text;

public class CartLine
{
    public string name;
    public float unitPrice;
    public float discountPercent;   // descuento que se obtiene si se gana el minijuego
    public int quantity;
    public bool discountApplied;

    public float Subtotal => unitPrice * quantity;
    public float DiscountAmount => discountApplied ? Subtotal * discountPercent / 100f : 0f;
    public float Total => Subtotal - DiscountAmount;
}

public static class ShoppingData
{
    public static string Currency = "$";

    public static readonly List<CartLine> Lines = new();

    public static bool MinigamePlayed { get; private set; }
    public static bool MinigameWon { get; private set; }
    public static CartLine OfferedLine { get; private set; }   // producto cuyo descuento se juega

    // Escritura
    public static void Clear()
    {
        Lines.Clear();
        MinigamePlayed = false;
        MinigameWon = false;
        OfferedLine = null;
    }

    public static void Add(string name, float unitPrice, float discountPercent)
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
            quantity = 1
        });
    }

    public static void OfferDiscount(CartLine line) => OfferedLine = line;

    public static void SetMinigameResult(bool won)
    {
        if (MinigamePlayed) return;
        MinigamePlayed = true;
        MinigameWon = won;
        if (won && OfferedLine != null) OfferedLine.discountApplied = true;
    }

    // Lectura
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

    public static CartLine FindDiscountCandidate()
    {
        CartLine best = null;
        foreach (var l in Lines)
            if (l.discountPercent > 0f && (best == null || l.discountPercent > best.discountPercent))
                best = l;
        return best;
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
                sb.Append("  (-").Append(l.discountPercent.ToString("0.##", CultureInfo.InvariantCulture))
                  .Append("% = ").Append(Money(l.Total)).Append(')');
            sb.Append('\n');
        }

        sb.Append('\n').Append("Subtotal: ").Append(Money(Subtotal));
        if (TotalDiscount > 0f) sb.Append('\n').Append("Descuento: -").Append(Money(TotalDiscount));
        sb.Append('\n').Append("TOTAL: ").Append(Money(Total));
        return sb.ToString();
    }
}