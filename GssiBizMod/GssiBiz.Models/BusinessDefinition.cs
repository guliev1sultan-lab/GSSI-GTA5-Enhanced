namespace GssiBiz.Models;

public sealed class BusinessDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Category { get; set; } = string.Empty;

	public WorldPosition Position { get; set; } = new WorldPosition();

	public WorldPosition PurchaseInteractionPoint { get; set; } = new WorldPosition();

	public WorldPosition? InteriorManagementPoint { get; set; }

	public int PurchasePrice { get; set; }

	public int BaseDailyIncome { get; set; }

	public int BlipSprite { get; set; }

	public int BlipColor { get; set; }
}
