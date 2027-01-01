using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using IndustrialDispatch.Simulation;

namespace IndustrialDispatch;

/// <summary>Presentation-only CC0 artwork integration. No textures or colors participate in gameplay state.</summary>
internal sealed class CampaignArt
{
    private readonly Texture2D _factory, _city, _cityExtension, _indoor;
    private readonly Texture2D[] _vehicles = new Texture2D[5];
    // Freight-4 is not present in the supplied assets.
    private readonly int[] _freightIds = { 1, 2, 3, 5, 6, 7, 8, 9, 10 };
    private readonly Texture2D[] _freight = new Texture2D[9];

    public CampaignArt(ContentManager content)
    {
        _factory = content.Load<Texture2D>("Textures/Tilesets/Factory");
        // Despite its filename, the city "_magenta" PNG has an actual alpha channel.
        _city = content.Load<Texture2D>("Textures/Tilesets/ModernCity/Spritesheet/roguelikeCity_magenta");
        _cityExtension = content.Load<Texture2D>("Textures/Tilesets/CityExtension");
        _indoor = content.Load<Texture2D>("Textures/Tilesets/Indoor/Spritesheet/roguelikeIndoor_transparent");
        for (int i=0; i<_vehicles.Length; i++)
            _vehicles[i] = content.Load<Texture2D>($"Textures/Vehicles/Vehicle{i+1}");
        for (int i=0; i<_freight.Length; i++)
            _freight[i] = content.Load<Texture2D>($"Textures/Props/Freight/Freight-{_freightIds[i]}");
    }

    private static Rectangle SeparatedTile(int col, int row) => new(col*17,row*17,16,16);

    public void Tile(SpriteBatch batch, Rectangle dest, ContractTheme theme, TileKind kind)
    {
        // Keep conveyor cells visually recognizable in every district.
        if (kind == TileKind.Belt)
        {
            batch.Draw(_factory,dest,new Rectangle(64,0,16,16),new Color(120,176,168));
            return;
        }

        bool wall = kind == TileKind.Wall;
        if (theme == ContractTheme.Warehouse)
        {
            var tile = wall ? SeparatedTile(0,12) : SeparatedTile(24,0);
            batch.Draw(_indoor,dest,tile,wall ? new Color(146,143,130) : new Color(120,111,98));
        }
        else if (theme is ContractTheme.City or ContractTheme.NightCity)
        {
            // Building facade from CityExtension; paved road from the original city pack.
            bool night = theme == ContractTheme.NightCity;
            if (wall)
                batch.Draw(_cityExtension,dest,new Rectangle(night?512:128,64,32,32),night?new Color(95,121,159):new Color(180,188,174));
            else
                batch.Draw(_city,dest,SeparatedTile(10,20),night?new Color(100,115,148):new Color(135,148,142));
        }
        else
        {
            var src = wall ? new Rectangle(112,32,16,16) : new Rectangle(0,0,16,16);
            batch.Draw(_factory,dest,src,wall?new Color(142,155,161):new Color(74,108,108));
        }
    }

    public void Vehicle(SpriteBatch batch, Rectangle cell, int index, Direction facing)
    {
        Texture2D tex = _vehicles[Math.Abs(index % _vehicles.Length)];
        float angle = facing switch { Direction.East=>MathHelper.PiOver2, Direction.South=>MathHelper.Pi, Direction.West=>-MathHelper.PiOver2, _=>0f };
        float scale = Math.Min(28f/tex.Width, 38f/tex.Height);
        batch.Draw(tex,new Vector2(cell.Center.X,cell.Center.Y),null,Color.White,angle,
            new Vector2(tex.Width/2f,tex.Height/2f),scale,SpriteEffects.None,0);
    }

    public void Freight(SpriteBatch batch, Rectangle dest, long cargoId, int districtIndex)
    {
        int i = (int)(((cargoId-1)%_freight.Length + districtIndex)%_freight.Length);
        batch.Draw(_freight[i],dest,Color.White);
    }
}
