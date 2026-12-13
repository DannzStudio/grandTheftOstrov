using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;


public class MapEditor : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;
    private FontSystem _fontSystem;

    // camera
    private Vector2 _camPos = Vector2.Zero;
    private float _camZoom = 1f;

    // gui
    private readonly List<GuiButton> _buttons = new();

    // actions

    ToolAction currentAction = null;

    List<Object> objects = new();

    private KeyboardState _prevKey;
    private MouseState _prevMouse;

    public MapEditor()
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

        _fontSystem = new FontSystem();
        _fontSystem.AddFont(File.ReadAllBytes(@"C:\Windows\Fonts\arial.ttf"));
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
            currentActionClicks = 0;
            currentAction = new PlaceRoad(10);
        });

        AddButton("Place Main Road", new Rectangle(250, 12, 110, 32), Color.Gray, () =>
        {
            currentActionClicks = 0;
            currentAction = new PlaceRoad(20);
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
        bool rightClicked = mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;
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

            if(!guiHit && currentAction != null)
            {
                Point pos = GetMousePointToWorld(mouse.Position);
                UseAction(pos);
            }
        }

        if(rightClicked && currentAction != null)
        {
            currentAction.End();
        }
        
        if (!guiHit)
        {
            UpdateCamera(key, mouse, dt);
        }

        _prevKey = key;
        _prevMouse = mouse;
        base.Update(gameTime);
    }

    int currentActionClicks;

    private void UseAction(Point pos)
    {
        if (currentActionClicks == 0) currentAction.Start(pos, this);
        if (currentActionClicks > 0) currentAction.Place(pos);

        currentActionClicks++;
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
        if(currentAction != null) currentAction.Draw(_spriteBatch, _pixel);

        foreach(Object obj in objects)
        {
            obj.Draw(_spriteBatch, _pixel);
        }

        _spriteBatch.End();

        // Gui
        var mousePos = Mouse.GetState().Position;
        _spriteBatch.Begin();
        foreach (var btn in _buttons)
        {
            btn.Draw(_spriteBatch, _fontSystem, _pixel, mousePos);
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

    private Point GetMousePointToWorld(Point mousePos)
    {
        Vector2 temp = ScreenToWorld(mousePos.ToVector2(), _camZoom);
        Point mousePointInWorld = temp.ToPoint();

        return mousePointInWorld;
    }

    private Vector2 ScreenToWorld(Vector2 screenPos, float? zoomOverride = null)
    {
        float z = zoomOverride ?? _camZoom;
        Matrix mat = Matrix.CreateTranslation(new Vector3(-_camPos, 0f)) *
                     Matrix.CreateScale(z, z, 1f) *
                     Matrix.CreateTranslation(new Vector3(GraphicsDevice.Viewport.Width * 0.5f, GraphicsDevice.Viewport.Height * 0.5f, 0f));
        return Vector2.Transform(screenPos, Matrix.Invert(mat));
    }

    private class ToolAction
    {
        public virtual void Start(Point startPos, MapEditor mp)
        {

        }
        public virtual void Place(Point placePos)
        {

        }

        public virtual void End()
        {
            
        }

        public virtual void Draw(SpriteBatch sb, Texture2D pixel)
        {

        }
    }

    private sealed class PlaceRoad : ToolAction
    {
        private Point firstPoint;
        private Point lastPoint;
        private Point middlePoint;

        private Rectangle middleRect;
        private int clickCount;

        private float segmentSpacing = 4f;

        private int width = 10;

        MapEditor mapEditor;

        private readonly List<Rectangle> rects = new();

        public PlaceRoad(int w)
        {
            width = w;
        }

        public override void Start(Point startPos, MapEditor mp)
        {
            mapEditor = mp;

            rects.Clear();
            firstPoint = startPos;
            lastPoint = startPos;
            middlePoint = startPos;
            middleRect = Rectangle.Empty;

            rects.Add(new Rectangle(startPos - new Point(width / 2, width / 2), new Point(width, width)));
            clickCount = 1;
        }

        public override void Place(Point placePos)
        {
            if (clickCount == 1)
            {
                lastPoint = placePos;
                middlePoint = CalculateMiddlePoint(firstPoint, lastPoint);
                middleRect = new Rectangle(middlePoint - new Point(width /2, width /2), new Point(width, width));

                CalculateBezierCurve();
            }
            else
            {
                middlePoint = placePos;
                middleRect = new Rectangle(middlePoint - new Point(width / 2, width / 2), new Point(width, width));

                CalculateBezierCurve();
            }

            clickCount++;
        }

        private static Point CalculateMiddlePoint(Point first, Point last)
        {
            return new Point((first.X + last.X) / 2, (first.Y + last.Y) / 2);
        }

        private void CalculateBezierCurve()
        {
            rects.Clear();

            Vector2 p1 = firstPoint.ToVector2();
            Vector2 p2 = middlePoint.ToVector2();
            Vector2 p3 = lastPoint.ToVector2();

            float approxLength = Vector2.Distance(p1, p2) + Vector2.Distance(p2, p3);
            int steps = Math.Clamp((int)(approxLength / Math.Max(4f, segmentSpacing)), 6, 500);

            Point halfSize = new Point(width / 2, width / 2);
            Point fullSize = new Point(width, width);

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                float tt = t * t;
                float uu = u * u;

                Vector2 pCurrent = (uu * p1) + (2f * u * t * p2) + (tt * p3);
                rects.Add(new Rectangle(pCurrent.ToPoint() - halfSize, fullSize));
            }
        }

        public override void End()
        {
            mapEditor.objects.Add(new Road(rects));
            mapEditor.currentActionClicks = 0;
            mapEditor.currentAction = new PlaceRoad(width);

        }

        public override void Draw(SpriteBatch sb, Texture2D pixel)
        {
            foreach (Rectangle rect in rects)
            {
                sb.Draw(pixel, rect, Color.Gray);
            }

            if (middleRect != Rectangle.Empty)
            {
                sb.Draw(pixel, middleRect, Color.Black);
            }
        }
    }

    private class Object
    {
        public virtual void Draw(SpriteBatch sb, Texture2D pixel)
        {
            
        }
    }

    private class Road : Object
    {
        List<Rectangle> rects;

        public Road(List<Rectangle> r)
        {
            rects = r;
        }

        public override void Draw(SpriteBatch sb, Texture2D pixel)
        {
            foreach (Rectangle rect in rects)
            {
                sb.Draw(pixel, rect, Color.Gray);
            }
        }
    }


    private sealed class GuiButton
    {
        public string Text;
        public Rectangle Bounds;
        public Color Color;
        public Action OnClick;

        public SpriteFont font;

        public void Draw(SpriteBatch sb, FontSystem _fontSystem, Texture2D pixel, Point mousePos)
        {
            bool hover = Bounds.Contains(mousePos);
            Color bg = hover ? Color.Lerp(Color, Color.White, 0.2f) : Color;
            var font = _fontSystem.GetFont(16);

            sb.Draw(pixel, Bounds, bg);
            sb.Draw(pixel, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 2), Color.White * 0.4f);
            sb.Draw(pixel, new Rectangle(Bounds.X, Bounds.Bottom - 2, Bounds.Width, 2), Color.Black * 0.4f);


            sb.DrawString(font, Text, new Vector2(Bounds.X, Bounds.Y), Color.Black);
        }
    }
}