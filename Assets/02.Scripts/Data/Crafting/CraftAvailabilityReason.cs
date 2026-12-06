namespace UPlayGround.Data.Crafting
{
    public enum CraftAvailabilityReason
    {
        Available,
        DatabaseNotLoaded,
        InvalidRecipe,
        InvalidQuantity,
        InvalidResult,
        Locked,
        AlreadyCrafting,
        NotEnoughCost,
        NotEnoughIngredients,
        /// <summary>수량은 갖췄지만 재료로 쓸 장비를 장착 중이다.</summary>
        IngredientEquipped,
    }
}
