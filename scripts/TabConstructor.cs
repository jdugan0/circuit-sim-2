using System;
using System.ComponentModel;
using Godot;

public partial class TabConstructor : TextureButton
{
	[Export]
	PackedScene buttonPrefab;

	[Export]
	PackedScene voltButtonPrefab;

	[Export]
	Godot.Collections.Array<ComponentLayout> components = new();

	[Export]
	VBoxContainer target;

	[Export]
	bool openOnStart;

	public override void _Ready()
	{
		Pressed += OnPressed;
		if (openOnStart)
		{
			OnPressed();
		}
	}

	public void OnPressed()
	{
		foreach (Node child in target.GetChildren())
		{
			child.QueueFree();
		}
		foreach (ComponentLayout layout in components)
		{
			if (layout.computer is VoltMeter)
			{
				Control button = voltButtonPrefab.Instantiate<Control>();
				target.AddChild(button);
			}
			else
			{
				DragAndDropButton button = buttonPrefab.Instantiate<DragAndDropButton>();
				button.layout = layout;
				target.AddChild(button);
			}
		}
	}
}
