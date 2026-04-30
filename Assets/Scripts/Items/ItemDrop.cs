namespace MyProject.Items
{
    public readonly struct ItemDrop
    {
        public ItemDrop(ItemDefinition item, int amount)
        {
            Item = item;
            Amount = amount;
        }

        public ItemDefinition Item { get; }
        public int Amount { get; }
        public bool IsValid => Item != null && Amount > 0;
    }
}
