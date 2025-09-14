namespace Win_Forms_App.Data;

public class MealPlanItem
{
    public int Id { get; set; }
    public int MealPlanId { get; set; }
    public MealPlan? MealPlan { get; set; }

    public int FoodItemId { get; set; }
    public FoodItem? FoodItem { get; set; }

    public double Portion { get; set; }
    public string? MealTime { get; set; }
}
