// Topic Tags: Data+Migrations; Docs+Onboarding
// Role: Master food catalog entry used by meal plans & diet entries (nutritional metadata source).
// WALKTHROUGH SUMMARY:
// - POCO entity (EF Core) with scalar nutrition properties (per base portion).
// - Id primary key via convention; Name required (seeded in DietContext / FoodsContext).
// - Doubles chosen for simple arithmetic (no micro precision needed here).
// - Referenced by: MealPlanItem (FoodItemId) and DietEntryItem (FoodItemId).

namespace Win_Forms_App.Data;

public class FoodItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // Display label
    public double Calories { get; set; } // kcal per portion
    public double Protein { get; set; }  // grams per portion
    public double Carbs { get; set; }    // grams per portion
    public double Fat { get; set; }      // grams per portion
}
