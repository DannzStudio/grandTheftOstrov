using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;


public class Game2 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;

    // camera
    private Vector2 _camPos = Vector2.Zero;
    private float _camZoom = 1f;

    // gui
    private readonly List<GuiButton> _buttons = new();


    private KeyboardState _prevKey;
    private MouseState _prevMouse;

    public Game2()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
    }

    protected override void Initialize()
    {
        _graphics.PreferredBackBufferWidth = 1280;
        _graphics.PreferredBackBufferHeight = 720;
        _graphics.ApplyChanges();

        InitGui();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void UnloadContent()
    {
        _pixel?.Dispose();
        base.UnloadContent();
    }


    private void InitGui()
    {
        _buttons.Clear();

        AddButton("Reset Cam", new Rectangle(12, 12, 110, 32), Color.SteelBlue, () =>
        {
            _camPos = Vector2.Zero;
            _camZoom = 1f;
        });

        AddButton("Place Road", new Rectangle(130, 12, 110, 32), Color.Gray, () =>
        {

        });
    }

    private void AddButton(string text, Rectangle bounds, Color color, Action onClick)
    {
        _buttons.Add(new GuiButton
        {
            Text = text,
            Bounds = bounds,
            Color = color,
            OnClick = onClick
        });
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var key = Keyboard.GetState();
        var mouse = Mouse.GetState();

        bool leftClicked = mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;
        bool guiHit = false;

        if (leftClicked)
        {
            foreach (var btn in _buttons)
            {
                if (btn.Bounds.Contains(mouse.Position))
                {
                    btn.OnClick?.Invoke();
                    guiHit = true;
                    break;
                }
            }
        }

        if (!guiHit)
        {
            UpdateCamera(key, mouse, dt);
        }

        _prevKey = key;
        _prevMouse = mouse;
        base.Update(gameTime);
    }

    private void UpdateCamera(KeyboardState key, MouseState mouse, float dt)
    {
        float speed = 600f / _camZoom;
        Vector2 move = Vector2.Zero;

        if (key.IsKeyDown(Keys.W) || key.IsKeyDown(Keys.Up)) move.Y -= 1;
        if (key.IsKeyDown(Keys.S) || key.IsKeyDown(Keys.Down)) move.Y += 1;
        if (key.IsKeyDown(Keys.A) || key.IsKeyDown(Keys.Left)) move.X -= 1;
        if (key.IsKeyDown(Keys.D) || key.IsKeyDown(Keys.Right)) move.X += 1;

        if (move != Vector2.Zero)
        {
            move.Normalize();
            _camPos += move * speed * dt;
        }

        // middle mouse
        if (mouse.MiddleButton == ButtonState.Pressed && _prevMouse.MiddleButton == ButtonState.Pressed)
        {
            Vector2 delta = (mouse.Position - _prevMouse.Position).ToVector2();
            _camPos -= delta / _camZoom;
        }

        // zoom
        int wheel = mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue;
        if (wheel != 0)
        {
            float oldZoom = _camZoom;
            _camZoom = Math.Clamp(_camZoom + Math.Sign(wheel) * 0.1f, 0.25f, 3f);

            Vector2 screenMouse = mouse.Position.ToVector2();
            _camPos += ScreenToWorld(screenMouse, oldZoom) - ScreenToWorld(screenMouse, _camZoom);
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        // BG
        GraphicsDevice.Clear(new Color(75, 118, 72));

        // Camera
        _spriteBatch.Begin(transformMatrix: GetCameraMatrix());
        DrawGrid(128, 3000);
        _spriteBatch.End();

        // Gui
        var mousePos = Mouse.GetState().Position;
        _spriteBatch.Begin();
        foreach (var btn in _buttons)
        {
            btn.Draw(_spriteBatch, _pixel, mousePos);
        }
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawGrid(int step, int halfSize)
    {
        Color lineCol = Color.White * 0.1f;
        for (int x = -halfSize; x <= halfSize; x += step)
            _spriteBatch.Draw(_pixel, new Rectangle(x, -halfSize, 1, halfSize * 2), lineCol);
        for (int y = -halfSize; y <= halfSize; y += step)
            _spriteBatch.Draw(_pixel, new Rectangle(-halfSize, y, halfSize * 2, 1), lineCol);
    }

    private Matrix GetCameraMatrix()
    {
        return Matrix.CreateTranslation(new Vector3(-_camPos, 0f)) *
               Matrix.CreateScale(_camZoom, _camZoom, 1f) *
               Matrix.CreateTranslation(new Vector3(GraphicsDevice.Viewport.Width * 0.5f, GraphicsDevice.Viewport.Height * 0.5f, 0f));
    }

    private Vector2 ScreenToWorld(Vector2 screenPos, float? zoomOverride = null)
    {
        float z = zoomOverride ?? _camZoom;
        Matrix mat = Matrix.CreateTranslation(new Vector3(-_camPos, 0f)) *
                     Matrix.CreateScale(z, z, 1f) *
                     Matrix.CreateTranslation(new Vector3(GraphicsDevice.Viewport.Width * 0.5f, GraphicsDevice.Viewport.Height * 0.5f, 0f));
        return Vector2.Transform(screenPos, Matrix.Invert(mat));
    }

    private sealed class GuiButton
    {
        public string Text;
        public Rectangle Bounds;
        public Color Color;
        public Action OnClick;

        public SpriteFont font;

        public void Draw(SpriteBatch sb, Texture2D pixel, Point mousePos)
        {
            bool hover = Bounds.Contains(mousePos);
            Color bg = hover ? Color.Lerp(Color, Color.White, 0.2f) : Color;

            sb.Draw(pixel, Bounds, bg);
            sb.Draw(pixel, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 2), Color.White * 0.4f);
            sb.Draw(pixel, new Rectangle(Bounds.X, Bounds.Bottom - 2, Bounds.Width, 2), Color.Black * 0.4f);


            sb.DrawString(font, Text, new Vector2(Bounds.X, Bounds.Y), Color.Black);
        }
    }
}