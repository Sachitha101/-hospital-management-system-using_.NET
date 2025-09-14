namespace Win_Forms_App.Data;

public class DietEntryItem
{
    public int Id { get; set; }
    public int DietEntryId { get; set; }
    public DietEntry? DietEntry { get; set; }

    public int FoodItemId { get; set; }
    public FoodItem? FoodItem { get; set; }

    public double Portion { get; set; }
}
