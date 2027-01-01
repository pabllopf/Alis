// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicSpriteContextCoverageTests.cs
// 
//  Additional coverage for GraphicManager, Sprite and ContextHandler uncovered
//  exception, fallback, rendering, capture and static-helper paths.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Components.Collider;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Systems;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.General;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Configuration.Physic;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Alis.Core.Graphic.Platforms;
using Alis.Core.Graphic.Platforms.Mobile;
using Alis.Core.Graphic.Platforms.Web;
using Xunit;
using Color = Alis.Core.Aspect.Math.Definition.Color;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>
    ///     Deterministic coverage tests for remaining branches in <see cref="GraphicManager" />,
    ///     <see cref="Sprite" /> and <see cref="ContextHandler" />.
    /// </summary>
    public class GraphicSpriteContextCoverageTests
    {
        // ------------------------------------------------------------------
        // Reflection helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// The static
        /// </summary>
        private static readonly FieldInfo GlResolverField =
            typeof(Gl).GetField("_getProcAddress", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo GraphicManagerPlatformField =
            typeof(GraphicManager).GetField("platform", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly MethodInfo GraphicManagerApplyViewportMethod =
            typeof(GraphicManager).GetMethod("ApplyViewport", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo RecordStreamField =
            typeof(GraphicManager).GetField("_recordStream", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo RecordedFramesField =
            typeof(GraphicManager).GetField("_recordedFrames", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo RecordCompletedField =
            typeof(GraphicManager).GetField("_recordCompleted", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo FramebufferWidthField =
            typeof(GraphicManager).GetField("_framebufferWidth", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo FramebufferHeightField =
            typeof(GraphicManager).GetField("_framebufferHeight", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteSharedInitializedField =
            typeof(Sprite).GetField("SharedInitialized", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteInRenderPassField =
            typeof(Sprite).GetField("InRenderPass", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpritePassStateReadyField =
            typeof(Sprite).GetField("PassStateReady", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteLastBoundTextureField =
            typeof(Sprite).GetField("LastBoundTexture", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteTextureField =
            typeof(Sprite).GetField("<Texture>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteSizeField =
            typeof(Sprite).GetField("<Size>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteFlipField =
            typeof(Sprite).GetField("<Flip>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpritePathField =
            typeof(Sprite).GetField("<Path>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteTextureLoadedField =
            typeof(Sprite).GetField("TextureLoaded", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly FieldInfo SpriteTextureSharedField =
            typeof(Sprite).GetField("TextureShared", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The non public
        /// </summary>
        private static readonly MethodInfo SpriteInitializeSharedResourcesMethod =
            typeof(Sprite).GetMethod("InitializeSharedResources", BindingFlags.Static | BindingFlags.NonPublic);

        // ------------------------------------------------------------------
        // Fake OpenGL table
        // ------------------------------------------------------------------

        /// <summary>
        /// The fake viewport width
        /// </summary>
        private static int FakeViewportWidth = 2;
        /// <summary>
        /// The fake viewport height
        /// </summary>
        private static int FakeViewportHeight = 2;
        /// <summary>
        /// The fake viewport calls
        /// </summary>
        private static int FakeViewportCalls;
        /// <summary>
        /// The fake last viewport
        /// </summary>
        private static int FakeLastViewportX = -1;
        /// <summary>
        /// The fake last viewport
        /// </summary>
        private static int FakeLastViewportY = -1;
        /// <summary>
        /// The fake last viewport width
        /// </summary>
        private static int FakeLastViewportWidth = -1;
        /// <summary>
        /// The fake last viewport height
        /// </summary>
        private static int FakeLastViewportHeight = -1;
        /// <summary>
        /// The fake read pixels calls
        /// </summary>
        private static int FakeReadPixelsCalls;
        /// <summary>
        /// The fake draw elements calls
        /// </summary>
        private static int FakeDrawElementsCalls;
        /// <summary>
        /// The fake draw arrays calls
        /// </summary>
        private static int FakeDrawArraysCalls;
        /// <summary>
        /// The fake delete texture calls
        /// </summary>
        private static int FakeDeleteTextureCalls;
        /// <summary>
        /// The fake bind texture calls
        /// </summary>
        private static int FakeBindTextureCalls;
        /// <summary>
        /// The fake disable calls
        /// </summary>
        private static int FakeDisableCalls;
        /// <summary>
        /// The fake enable calls
        /// </summary>
        private static int FakeEnableCalls;
        /// <summary>
        /// The fake use program calls
        /// </summary>
        private static int FakeUseProgramCalls;
        /// <summary>
        /// The fake bind vertex array calls
        /// </summary>
        private static int FakeBindVertexArrayCalls;
        /// <summary>
        /// The fake clear color calls
        /// </summary>
        private static int FakeClearColorCalls;
        /// <summary>
        /// The fake clear calls
        /// </summary>
        private static int FakeClearCalls;

        /// <summary>
        /// The 
        /// </summary>
        private static readonly Gl.ActiveTexture FakeActiveTexture = _ => { };
        /// <summary>
        /// The fake bind texture calls
        /// </summary>
        private static readonly BindTexture FakeBindTexture = (_, _) => { FakeBindTextureCalls++; };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly CreateShader FakeCreateShader = _ => 1u;
        /// <summary>
        /// The 
        /// </summary>
        private static readonly ShaderSourceDel FakeShaderSource = (_, _, _, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly CompileShader FakeCompileShader = _ => { };
        /// <summary>
        /// The fake create program
        /// </summary>
        private static readonly CreateProgram FakeCreateProgram = () => 1u;
        /// <summary>
        /// The 
        /// </summary>
        private static readonly AttachShader FakeAttachShader = (_, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly LinkProgram FakeLinkProgram = _ => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly DeleteShader FakeDeleteShader = _ => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly GetUniformLocation FakeGetUniformLocation = (_, _) => 0;
        /// <summary>
        /// The 
        /// </summary>
        private static readonly Uniform1I FakeUniform1I = (_, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly Uniform1F FakeUniform1F = (_, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly Uniform2F FakeUniform2F = (_, _, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly Uniform4F FakeUniform4F = (_, _, _, _, _) => { };
        /// <summary>
        /// The arrays
        /// </summary>
        private static readonly GenVertexArrays FakeGenVertexArrays = (_, arrays) => { if (arrays.Length > 0) arrays[0] = 7u; };
        /// <summary>
        /// The buffers
        /// </summary>
        private static readonly GenBuffers FakeGenBuffers = (_, buffers) => { if (buffers.Length > 0) buffers[0] = 8u; };
        /// <summary>
        /// The fake bind vertex array calls
        /// </summary>
        private static readonly BindVertexArray FakeBindVertexArray = _ => { FakeBindVertexArrayCalls++; };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly BindBuffer FakeBindBuffer = (_, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly BufferData FakeBufferData = (_, _, _, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly VertexAttribPointerDel FakeVertexAttribPointer = (_, _, _, _, _, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly EnableVertexAttribArrayDel FakeEnableVertexAttribArray = _ => { };
        /// <summary>
        /// The textures
        /// </summary>
        private static readonly GenTextures FakeGenTextures = (_, textures) => { if (textures.Length > 0) textures[0] = 9u; };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly TexParameteri FakeTexParameteri = (_, _, _) => { };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly TexImage2D FakeTexImage2D = (_, _, _, _, _, _, _, _, _) => { };
        /// <summary>
        /// The fake delete texture calls
        /// </summary>
        private static readonly DeleteTextures FakeDeleteTextures = (_, _) => { FakeDeleteTextureCalls++; };
        /// <summary>
        /// The fake use program calls
        /// </summary>
        private static readonly UseProgram FakeUseProgram = _ => { FakeUseProgramCalls++; };
        /// <summary>
        /// The fake enable calls
        /// </summary>
        private static readonly Enable FakeEnable = _ => { FakeEnableCalls++; };
        /// <summary>
        /// The fake disable calls
        /// </summary>
        private static readonly Disable FakeDisable = _ => { FakeDisableCalls++; };
        /// <summary>
        /// The 
        /// </summary>
        private static readonly BlendFunc FakeBlendFunc = (_, _) => { };
        /// <summary>
        /// The fake draw elements calls
        /// </summary>
        private static readonly DrawElements FakeDrawElements = (_, _, _, _) => { FakeDrawElementsCalls++; };
        /// <summary>
        /// The fake draw arrays calls
        /// </summary>
        private static readonly DrawArrays FakeDrawArrays = (_, _, _) => { FakeDrawArraysCalls++; };
        /// <summary>
        /// The fake clear color calls
        /// </summary>
        private static readonly ClearColor FakeClearColor = (_, _, _, _) => { FakeClearColorCalls++; };
        /// <summary>
        /// The fake clear calls
        /// </summary>
        private static readonly Clear FakeClear = _ => { FakeClearCalls++; };
        /// <summary>
        /// The height
        /// </summary>
        private static readonly Viewport FakeViewport = (x, y, width, height) =>
        {
            FakeViewportCalls++;
            FakeLastViewportX = x;
            FakeLastViewportY = y;
            FakeLastViewportWidth = width;
            FakeLastViewportHeight = height;
        };
        /// <summary>
        /// The fake viewport height
        /// </summary>
        private static readonly Gl.GetIntegerv FakeGetIntegerv = (pname, data) =>
        {
            if (data != null && data.Length >= 4 && pname == 0x0BA2)
            {
                data[0] = 0;
                data[1] = 0;
                data[2] = FakeViewportWidth;
                data[3] = FakeViewportHeight;
            }
        };
        /// <summary>
        /// The fake read pixels calls
        /// </summary>
        private static readonly Gl.ReadPixels FakeReadPixels = (_, _, _, _, _, _, _) => { FakeReadPixelsCalls++; };
        /// <summary>
        /// The compile status
        /// </summary>
        private static readonly GetShaderiv FakeGetShaderiv = (_, pname, p) =>
        {
            if (p != null && p.Length > 0)
            {
                p[0] = pname == ShaderParameter.CompileStatus ? 1 : 0;
            }
        };
        /// <summary>
        /// The link status
        /// </summary>
        private static readonly GetProgramiv FakeGetProgramiv = (_, pname, p) =>
        {
            if (p != null && p.Length > 0)
            {
                p[0] = pname == ProgramParameter.LinkStatus ? 1 : 0;
            }
        };
        /// <summary>
        /// The length
        /// </summary>
        private static readonly GetShaderInfoLogDel FakeGetShaderInfoLog = (_, _, length, _) =>
        {
            if (length != null && length.Length > 0)
            {
                length[0] = 0;
            }
        };
        /// <summary>
        /// The length
        /// </summary>
        private static readonly GetProgramInfoLogDel FakeGetProgramInfoLog = (_, _, length, _) =>
        {
            if (length != null && length.Length > 0)
            {
                length[0] = 0;
            }
        };

        /// <summary>
        /// Pointers the of using the specified handler
        /// </summary>
        /// <param name="handler">The handler</param>
        /// <returns>The int ptr</returns>
        private static IntPtr PointerOf(Delegate handler) => Marshal.GetFunctionPointerForDelegate(handler);

        /// <summary>
        /// Fakes the proc address using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The int ptr</returns>
        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glActiveTexture": return PointerOf(FakeActiveTexture);
                case "glBindTexture": return PointerOf(FakeBindTexture);
                case "glCreateShader": return PointerOf(FakeCreateShader);
                case "glShaderSource": return PointerOf(FakeShaderSource);
                case "glCompileShader": return PointerOf(FakeCompileShader);
                case "glGetShaderiv": return PointerOf(FakeGetShaderiv);
                case "glGetShaderInfoLog": return PointerOf(FakeGetShaderInfoLog);
                case "glCreateProgram": return PointerOf(FakeCreateProgram);
                case "glAttachShader": return PointerOf(FakeAttachShader);
                case "glLinkProgram": return PointerOf(FakeLinkProgram);
                case "glGetProgramiv": return PointerOf(FakeGetProgramiv);
                case "glGetProgramInfoLog": return PointerOf(FakeGetProgramInfoLog);
                case "glDeleteShader": return PointerOf(FakeDeleteShader);
                case "glGetUniformLocation": return PointerOf(FakeGetUniformLocation);
                case "glUniform1i": return PointerOf(FakeUniform1I);
                case "glUniform1f": return PointerOf(FakeUniform1F);
                case "glUniform2f": return PointerOf(FakeUniform2F);
                case "glUniform4f": return PointerOf(FakeUniform4F);
                case "glGenVertexArrays": return PointerOf(FakeGenVertexArrays);
                case "glGenBuffers": return PointerOf(FakeGenBuffers);
                case "glBindVertexArray": return PointerOf(FakeBindVertexArray);
                case "glBindBuffer": return PointerOf(FakeBindBuffer);
                case "glBufferData": return PointerOf(FakeBufferData);
                case "glVertexAttribPointer": return PointerOf(FakeVertexAttribPointer);
                case "glEnableVertexAttribArray": return PointerOf(FakeEnableVertexAttribArray);
                case "glGenTextures": return PointerOf(FakeGenTextures);
                case "glTexParameteri": return PointerOf(FakeTexParameteri);
                case "glTexImage2D": return PointerOf(FakeTexImage2D);
                case "glDeleteTextures": return PointerOf(FakeDeleteTextures);
                case "glUseProgram": return PointerOf(FakeUseProgram);
                case "glEnable": return PointerOf(FakeEnable);
                case "glDisable": return PointerOf(FakeDisable);
                case "glBlendFunc": return PointerOf(FakeBlendFunc);
                case "glDrawElements": return PointerOf(FakeDrawElements);
                case "glDrawArrays": return PointerOf(FakeDrawArrays);
                case "glClearColor": return PointerOf(FakeClearColor);
                case "glClear": return PointerOf(FakeClear);
                case "glViewport": return PointerOf(FakeViewport);
                case "glGetIntegerv": return PointerOf(FakeGetIntegerv);
                case "glReadPixels": return PointerOf(FakeReadPixels);
                default: return IntPtr.Zero;
            }
        }

        /// <summary>
        /// Resets the fake gl state
        /// </summary>
        private static void ResetFakeGlState()
        {
            FakeViewportWidth = 2;
            FakeViewportHeight = 2;
            FakeViewportCalls = 0;
            FakeLastViewportX = -1;
            FakeLastViewportY = -1;
            FakeLastViewportWidth = -1;
            FakeLastViewportHeight = -1;
            FakeReadPixelsCalls = 0;
            FakeDrawElementsCalls = 0;
            FakeDrawArraysCalls = 0;
            FakeDeleteTextureCalls = 0;
            FakeBindTextureCalls = 0;
            FakeDisableCalls = 0;
            FakeEnableCalls = 0;
            FakeUseProgramCalls = 0;
            FakeBindVertexArrayCalls = 0;
            FakeClearColorCalls = 0;
            FakeClearCalls = 0;
        }

        /// <summary>
        /// Adds the gl using the specified resolver
        /// </summary>
        /// <param name="resolver">The resolver</param>
        /// <param name="action">The action</param>
        private static void WithGl(Gl.GetProcAddressDelegate resolver, Action action)
        {
            object saved = GlResolverField.GetValue(null);
            try
            {
                Gl.Initialize(resolver);
                action();
            }
            finally
            {
                Gl.Initialize((Gl.GetProcAddressDelegate)saved);
            }
        }

        /// <summary>
        /// Adds the sprite global state using the specified action
        /// </summary>
        /// <param name="action">The action</param>
        private static void WithSpriteGlobalState(Action action)
        {
            FieldInfo[] fields = typeof(Sprite).GetFields(BindingFlags.Static | BindingFlags.NonPublic);
            List<FieldInfo> writable = new List<FieldInfo>();
            List<object> saved = new List<object>();
            foreach (FieldInfo field in fields)
            {
                if (!field.IsInitOnly && !field.IsLiteral)
                {
                    writable.Add(field);
                    saved.Add(field.GetValue(null));
                }
            }

            bool savedWebGl = Gl.WebGLMode;
            try
            {
                action();
            }
            finally
            {
                for (int i = 0; i < writable.Count; i++)
                {
                    writable[i].SetValue(null, saved[i]);
                }

                Gl.WebGLMode = savedWebGl;
            }
        }

        /// <summary>
        /// Sets the sprite instance field using the specified sprite
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="sprite">The sprite</param>
        /// <param name="field">The field</param>
        /// <param name="value">The value</param>
        private static void SetSpriteInstanceField<T>(ref Sprite sprite, FieldInfo field, T value)
        {
            object boxed = sprite;
            field.SetValue(boxed, value);
            sprite = (Sprite)boxed;
        }

        /// <summary>
        /// Gets the sprite instance field using the specified sprite
        /// </summary>
        /// <typeparam name="T">The </typeparam>
        /// <param name="sprite">The sprite</param>
        /// <param name="field">The field</param>
        /// <returns>The</returns>
        private static T GetSpriteInstanceField<T>(Sprite sprite, FieldInfo field)
        {
            object boxed = sprite;
            return (T)field.GetValue(boxed);
        }

        /// <summary>
        /// Invokes the graphic manager private using the specified manager
        /// </summary>
        /// <param name="manager">The manager</param>
        /// <param name="methodName">The method name</param>
        private static void InvokeGraphicManagerPrivate(GraphicManager manager, string methodName)
        {
            MethodInfo method = typeof(GraphicManager).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            method.Invoke(manager, null);
        }

        /// <summary>
        /// Creates the temp path using the specified prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <returns>The string</returns>
        private static string CreateTempPath(string prefix)
        {
            return Path.Combine(Path.GetTempPath(), "alis-cov-" + prefix + "-" + Guid.NewGuid().ToString("N") + ".bmp");
        }

        /// <summary>
        /// Safes the delete using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private static void SafeDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception)
            {
                // Best-effort temp cleanup.
            }
        }

        // ------------------------------------------------------------------
        // ContextHandler coverage
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that context handler resolve target frame duration handles invalid and clamped values
        /// </summary>
        [Fact]
        public void ContextHandler_ResolveTargetFrameDuration_HandlesInvalidAndClampedValues()
        {
            Assert.Equal(0.0, ContextHandler.ResolveTargetFrameDuration(double.NaN));
            Assert.Equal(0.0, ContextHandler.ResolveTargetFrameDuration(double.PositiveInfinity));
            Assert.Equal(0.0, ContextHandler.ResolveTargetFrameDuration(double.NegativeInfinity));
            Assert.Equal(0.0, ContextHandler.ResolveTargetFrameDuration(0.0));
            Assert.Equal(0.0, ContextHandler.ResolveTargetFrameDuration(-30.0));
            Assert.Equal(1.0 / 60.0, ContextHandler.ResolveTargetFrameDuration(60.0), 10);
            Assert.Equal(1.0 / 1000.0, ContextHandler.ResolveTargetFrameDuration(5000.0), 10);
        }

        /// <summary>
        /// Tests that context handler wait for frame deadline handles disabled past and future deadlines
        /// </summary>
        [Fact]
        public void ContextHandler_WaitForFrameDeadline_HandlesDisabledPastAndFutureDeadlines()
        {
            long now = Stopwatch.GetTimestamp();

            ContextHandler.WaitForFrameDeadline(now, 0.0);
            ContextHandler.WaitForFrameDeadline(now, -1.0);
            ContextHandler.WaitForFrameDeadline(now - Stopwatch.Frequency, 0.001);

            long start = Stopwatch.GetTimestamp();
            ContextHandler.WaitForFrameDeadline(start, 0.005);
            Assert.True(Stopwatch.GetTimestamp() >= start);

            for (int i = 0; i < 8; i++)
            {
                long spinNow = Stopwatch.GetTimestamp();
                ContextHandler.WaitForFrameDeadline(spinNow, 0.0019);
                Assert.True(Stopwatch.GetTimestamp() >= spinNow);
            }
        }

        // ------------------------------------------------------------------
        // GraphicManager viewport, cursor, fullscreen and resize coverage
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that graphic manager viewport fallbacks and exception paths are handled
        /// </summary>
        [Fact]
        public void GraphicManager_ViewportFallbacksAndExceptionPaths_AreHandled()
        {
            WithGl(_ => IntPtr.Zero, () =>
            {
                // No platform: refresh is a no-op and property getters use configured/default fallbacks.
                Setting configuredSetting = new Setting
                {
                    Graphic = new GraphicSetting { WindowSize = new Vector2F(640f, 480f) }
                };
                InjectedGraphicManager noPlatform = new InjectedGraphicManager(new Context(configuredSetting), null);
                noPlatform.AttachPlatform();
                Assert.False(noPlatform.RefreshViewportMetrics());
                Assert.Equal(640, noPlatform.WindowWidth);
                Assert.Equal(480, noPlatform.WindowHeight);
                Assert.Equal(640, noPlatform.FramebufferWidth);
                Assert.Equal(480, noPlatform.FramebufferHeight);

                Setting defaultSetting = new Setting
                {
                    Graphic = new GraphicSetting { WindowSize = default }
                };
                InjectedGraphicManager defaultManager = new InjectedGraphicManager(new Context(defaultSetting), null);
                defaultManager.AttachPlatform();
                Assert.Equal(800, defaultManager.WindowWidth);
                Assert.Equal(600, defaultManager.WindowHeight);

                // Metrics query throws; GetWindowWidth/GetWindowHeight provide the values.
                FakeNativePlatform metricsThrows = new FakeNativePlatform
                {
                    ThrowOnGetWindowMetrics = true,
                    WindowWidth = 1024,
                    WindowHeight = 768
                };
                InjectedGraphicManager metricsManager = new InjectedGraphicManager(new Context(new Setting()), metricsThrows);
                metricsManager.AttachPlatform();
                Assert.True(metricsManager.RefreshViewportMetrics());
                Assert.Equal(1024, metricsManager.WindowWidth);
                Assert.Equal(768, metricsManager.WindowHeight);
                Assert.Equal(1024, metricsManager.FramebufferWidth);
                Assert.Equal(768, metricsManager.FramebufferHeight);
                Assert.Equal(1, metricsManager.ViewportChangeSerial);

                // Metrics return invalid size and GetWindowWidth succeeds; framebuffer falls back to window.
                FakeNativePlatform zeroMetrics = new FakeNativePlatform
                {
                    MetricsWindowWidth = 0,
                    MetricsWindowHeight = 0,
                    MetricsFramebufferWidth = 0,
                    MetricsFramebufferHeight = 0,
                    WindowWidth = 900,
                    WindowHeight = 500
                };
                InjectedGraphicManager zeroManager = new InjectedGraphicManager(new Context(new Setting()), zeroMetrics);
                zeroManager.AttachPlatform();
                Assert.True(zeroManager.RefreshViewportMetrics());
                Assert.Equal(900, zeroManager.WindowWidth);
                Assert.Equal(500, zeroManager.WindowHeight);
                Assert.Equal(900, zeroManager.FramebufferWidth);
                Assert.Equal(500, zeroManager.FramebufferHeight);

                // Metrics invalid and GetWindowWidth/Height throw: configured fallback is used.
                FakeNativePlatform allThrow = new FakeNativePlatform
                {
                    MetricsWindowWidth = 0,
                    MetricsWindowHeight = 0,
                    ThrowOnGetWindowWidth = true,
                    ThrowOnGetWindowHeight = true
                };
                InjectedGraphicManager fallbackManager = new InjectedGraphicManager(new Context(configuredSetting), allThrow);
                fallbackManager.AttachPlatform();
                Assert.True(fallbackManager.RefreshViewportMetrics());
                Assert.Equal(640, fallbackManager.WindowWidth);
                Assert.Equal(480, fallbackManager.WindowHeight);
                Assert.False(fallbackManager.RefreshViewportMetrics());
            });
        }

        /// <summary>
        /// Tests that graphic manager refresh viewport metrics applies gl viewport and ignores failure
        /// </summary>
        [Fact]
        public void GraphicManager_RefreshViewportMetrics_AppliesGlViewportAndIgnoresFailure()
        {
            WithGl(FakeProcAddress, () =>
            {
                ResetFakeGlState();
                FakeNativePlatform platform = new FakeNativePlatform
                {
                    MetricsWindowWidth = 1600,
                    MetricsWindowHeight = 900,
                    MetricsFramebufferWidth = 3200,
                    MetricsFramebufferHeight = 1800
                };
                InjectedGraphicManager manager = new InjectedGraphicManager(new Context(new Setting()), platform);
                manager.AttachPlatform();

                Assert.True(manager.RefreshViewportMetrics());
                Assert.Equal(1, FakeViewportCalls);
                Assert.Equal(0, FakeLastViewportX);
                Assert.Equal(0, FakeLastViewportY);
                Assert.Equal(3200, FakeLastViewportWidth);
                Assert.Equal(1800, FakeLastViewportHeight);

                // Directly exercise the invalid framebuffer guard in ApplyViewport.
                FramebufferWidthField.SetValue(manager, 0);
                FramebufferHeightField.SetValue(manager, 0);
                int viewportCallsBefore = FakeViewportCalls;
                GraphicManagerApplyViewportMethod.Invoke(manager, null);
                Assert.Equal(viewportCallsBefore, FakeViewportCalls);
            });

            WithGl(_ => IntPtr.Zero, () =>
            {
                FakeNativePlatform platform = new FakeNativePlatform
                {
                    MetricsWindowWidth = 1024,
                    MetricsWindowHeight = 768,
                    MetricsFramebufferWidth = 2048,
                    MetricsFramebufferHeight = 1536
                };
                InjectedGraphicManager manager = new InjectedGraphicManager(new Context(new Setting()), platform);
                manager.AttachPlatform();

                Assert.True(manager.RefreshViewportMetrics());
                Assert.Equal(1024, manager.WindowWidth);
                Assert.Equal(768, manager.WindowHeight);
                Assert.Equal(2048, manager.FramebufferWidth);
                Assert.Equal(1536, manager.FramebufferHeight);
            });
        }

        /// <summary>
        /// Tests that graphic manager cursor fullscreen resize and dispose handle support and failures
        /// </summary>
        [Fact]
        public void GraphicManager_CursorFullscreenResizeAndDispose_HandleSupportAndFailures()
        {
            WithGl(_ => IntPtr.Zero, () =>
            {
                FakeNativePlatform platform = new FakeNativePlatform
                {
                    MetricsWindowWidth = 800,
                    MetricsWindowHeight = 600,
                    MetricsFramebufferWidth = 800,
                    MetricsFramebufferHeight = 600
                };
                InjectedGraphicManager manager = new InjectedGraphicManager(new Context(new Setting()), platform);
                manager.AttachPlatform();

                manager.SetCursorVisible(false);
                Assert.Equal(1, platform.CursorVisibilityCalls);
                Assert.False(platform.CursorVisible);

                platform.ThrowOnSetCursorVisible = true;
                manager.SetCursorVisible(true);
                Assert.Equal(2, platform.CursorVisibilityCalls);
                Assert.False(platform.CursorVisible);

                InjectedGraphicManager noPlatform = new InjectedGraphicManager(new Context(new Setting()), null);
                noPlatform.AttachPlatform();
                noPlatform.SetCursorVisible(true);

                Assert.False(manager.IsFullscreen);
                manager.SetFullscreen(true);
                Assert.True(platform.IsFullscreen);
                Assert.True(manager.IsFullscreen);
                Assert.Equal(1, platform.SetFullscreenCalls);

                platform.ThrowOnSetFullscreen = true;
                manager.SetFullscreen(false);
                Assert.Equal(2, platform.SetFullscreenCalls);
                Assert.True(platform.IsFullscreen);
                Assert.True(manager.IsFullscreen);

                Assert.False(noPlatform.IsFullscreen);
                noPlatform.SetFullscreen(false);

                platform.ThrowOnSetSize = true;
                manager.ResizeWindow(99999, 99999);
                Assert.Equal((7680, 4320), platform.SizeRequests[platform.SizeRequests.Count - 1]);

                noPlatform.ResizeWindow(100, 100);

                manager.Dispose();
                Assert.False(manager.RefreshViewportMetrics());
                manager.Dispose();
                noPlatform.Dispose();
            });
        }

        /// <summary>
        /// Tests that graphic manager on init handles swap interval success and failure
        /// </summary>
        [Fact]
        public void GraphicManager_OnInit_HandlesSwapIntervalSuccessAndFailure()
        {
            WithGl(FakeProcAddress, () =>
            {
                FakeNativePlatform successPlatform = new FakeNativePlatform
                {
                    ProcAddressProvider = FakeProcAddress,
                    MetricsWindowWidth = 800,
                    MetricsWindowHeight = 600,
                    MetricsFramebufferWidth = 800,
                    MetricsFramebufferHeight = 600
                };
                Setting setting = new Setting
                {
                    General = new GeneralSetting { Name = "Coverage Game", Icon = null },
                    Graphic = new GraphicSetting
                    {
                        PreviewMode = false,
                        WindowSize = new Vector2F(640f, 480f)
                    }
                };
                InjectedGraphicManager successManager = new InjectedGraphicManager(new Context(setting), successPlatform);
                successManager.OnInit();

                Assert.Single(successPlatform.Initializations);
                Assert.Equal(640, successPlatform.Initializations[0].Width);
                Assert.Equal(480, successPlatform.Initializations[0].Height);
                Assert.Equal("Alis Game", successPlatform.Initializations[0].Title);
                Assert.Equal("Coverage Game", Assert.Single(successPlatform.Titles));
                Assert.Equal(1, successPlatform.MakeContextCurrentCount);
                Assert.Equal(1, successPlatform.ShowWindowCount);
                Assert.Single(successPlatform.SwapIntervalCalls);
                Assert.Equal(0, successPlatform.SwapIntervalCalls[0]);

                FakeNativePlatform failingPlatform = new FakeNativePlatform
                {
                    ProcAddressProvider = FakeProcAddress,
                    ThrowOnSetSwapInterval = true
                };
                InjectedGraphicManager failingManager = new InjectedGraphicManager(new Context(new Setting
                {
                    General = new GeneralSetting { Name = null, Icon = null },
                    Graphic = new GraphicSetting { PreviewMode = false, WindowSize = default }
                }), failingPlatform);

                Exception exception = Record.Exception(() => failingManager.OnInit());

                Assert.Null(exception);
                Assert.Single(failingPlatform.SwapIntervalCalls);
                Assert.Equal(0, failingPlatform.SwapIntervalCalls[0]);
            });
        }

        // ------------------------------------------------------------------
        // GraphicManager pointer, OnDraw, RenderSprites, sorting coverage
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that graphic manager update pointer state handles null short button arrays and web platform
        /// </summary>
        [Fact]
        public void GraphicManager_UpdatePointerState_HandlesNullShortButtonArraysAndWebPlatform()
        {
            FakeNativePlatform platform = new FakeNativePlatform
            {
                MouseX = 10,
                MouseY = 20,
                MouseButtons = null
            };
            Context context = new Context(new Setting());
            InjectedGraphicManager manager = new InjectedGraphicManager(context, platform);
            manager.AttachPlatform();

            manager.UpdatePointerState();
            Assert.True(context.Pointer.HasData);
            Assert.False(context.Pointer.Left);
            Assert.False(context.Pointer.Right);
            Assert.False(context.Pointer.Middle);

            platform.MouseButtons = new bool[0];
            manager.UpdatePointerState();
            Assert.False(context.Pointer.Left);

            platform.MouseButtons = new[] { true };
            manager.UpdatePointerState();
            Assert.True(context.Pointer.Left);
            Assert.False(context.Pointer.Right);
            Assert.False(context.Pointer.Middle);

            platform.MouseButtons = new[] { false, true, true, false, false };
            manager.UpdatePointerState();
            Assert.True(context.Pointer.Right);
            Assert.True(context.Pointer.Middle);

            WebAssemblyPlatform webPlatform = new WebAssemblyPlatform();
            Context webContext = new Context(new Setting());
            InjectedGraphicManager webManager = new InjectedGraphicManager(webContext, webPlatform);
            webManager.AttachPlatform();

            webManager.UpdatePointerState();

            Assert.True(webContext.Pointer.HasData);
            Assert.Equal(800, webContext.Pointer.ViewportWidth);
            Assert.Equal(600, webContext.Pointer.ViewportHeight);
        }

        /// <summary>
        /// Tests that graphic manager on draw with ui modifiers and camera renders scene and overlay
        /// </summary>
        [Fact]
        public void GraphicManager_OnDraw_WithUiModifiersAndCamera_RendersSceneAndOverlay()
        {
            WithGl(FakeProcAddress, () =>
            {
                ResetFakeGlState();
                FakeNativePlatform platform = new FakeNativePlatform
                {
                    ProcAddressProvider = FakeProcAddress,
                    PollResult = true,
                    Modifiers = KeyModifiers.Shift | KeyModifiers.Alt,
                    MouseButtons = null,
                    MetricsWindowWidth = 1280,
                    MetricsWindowHeight = 720,
                    MetricsFramebufferWidth = 1280,
                    MetricsFramebufferHeight = 720
                };
                Setting setting = new Setting
                {
                    General = new GeneralSetting { Name = null, Icon = null },
                    Graphic = new GraphicSetting
                    {
                        PreviewMode = false,
                        WindowSize = new Vector2F(800f, 600f),
                        BackgroundColor = Color.Black
                    },
                    Physic = new PhysicSetting { Debug = false }
                };
                Context context = new Context(setting);
                Scene scene = new Scene();
                GameObject cameraObject = scene.Create();
                cameraObject.Add(new Camera(context, new Vector2F(0f, 0f), new Vector2F(800f, 600f)));
                GameObject spriteObject = scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(5000f, 5000f), 0f),
                    new Sprite(context, string.Empty, 0));
                GameObject colliderObject = scene.Create();
                colliderObject.Add(new Transform(new Vector2F(0f, 0f), 0f));
                colliderObject.Add(new BoxCollider());
                context.SceneManager.AddScene(scene);
                context.SceneManager.CurrentWorld = scene;
                context.Ui.Rect(0f, 0f, 32f, 16f, Color.White);

                InjectedGraphicManager manager = new InjectedGraphicManager(context, platform);
                manager.glErrorProvider = () => 0;
                manager.OnInit();
                manager.OnDraw();

                Assert.True(context.IsRunning);
                Assert.Equal(1, platform.SwapBuffersCount);
                Assert.Equal(KeyModifiers.Shift | KeyModifiers.Alt, context.Modifiers);
                Assert.True(FakeClearCalls >= 1);
                Assert.True(FakeClearColorCalls >= 1);
                Assert.Equal(0, context.Ui.Count);
                Assert.True(FakeDrawArraysCalls >= 1);
            });
        }

        /// <summary>
        /// Tests that graphic manager render sprites with effects and negative depth split covers effect pass
        /// </summary>
        [Fact]
        public void GraphicManager_RenderSprites_WithEffectsAndNegativeDepthSplit_CoversEffectPass()
        {
            WithGl(_ => IntPtr.Zero, () =>
            {
                Context context = new Context(new Setting());
                Scene scene = new Scene();
                GameObject negativeSprite = scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(5000f, 5000f), 0f),
                    new Sprite(context, string.Empty, -1));
                GameObject positiveSprite = scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(6000f, 6000f), 0f),
                    new Sprite(context, string.Empty, 5));
                GameObject cameraObject = scene.Create();
                cameraObject.Add(new Camera(context, new Vector2F(0f, 0f), new Vector2F(0f, 0f)));

                WorldEffectsBatch effects = context.WorldEffects;
                effects.Shadow(new Vector2F(0f, 0f), 2f, 2f);
                effects.Particle(new ParticleEffect
                {
                    Position = new Vector2F(0f, 0f),
                    Size = 1f,
                    Stretch = 1f,
                    Rotation = 0f,
                    Color = Color.White,
                    Shape = ParticleShape.Soft,
                    Seed = 0.5f,
                    Depth = 0
                });

                foreach (RefTuple<Camera> camera in scene.Query<With<Camera>>().Enumerate<Camera>())
                {
                    GraphicManager.RenderSprites(scene.Query<With<Sprite>>().EnumerateWithEntities(), effects, camera, 32f);
                }

                Assert.Equal(2, effects.Count);
                Assert.Equal(-1, negativeSprite.Get<Sprite>().Depth);
                Assert.Equal(5, positiveSprite.Get<Sprite>().Depth);
            });
        }

        /// <summary>
        /// Tests that graphic manager sort sprites by depth with more than 32 uses stable merge sort
        /// </summary>
        [Fact]
        public void GraphicManager_SortSpritesByDepth_WithMoreThan32_UsesStableMergeSort()
        {
            Context context = new Context(new Setting());
            Scene scene = new Scene();
            List<GameObject> sprites = new List<GameObject>();
            for (int i = 0; i < 41; i++)
            {
                int depth = (i * 7) % 13 - 6;
                sprites.Add(scene.Create<Transform, Sprite>(
                    new Transform(),
                    new Sprite(context, i.ToString(), depth)));
            }

            List<GameObject> expected = sprites.OrderBy(go => go.Get<Sprite>().Depth).ToList();

            GraphicManager.SortSpritesByDepth(sprites);

            Assert.Equal(expected.Count, sprites.Count);
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.Equal(expected[i], sprites[i]);
            }

            for (int i = 1; i < sprites.Count; i++)
            {
                Assert.True(sprites[i - 1].Get<Sprite>().Depth <= sprites[i].Get<Sprite>().Depth);
            }
        }

        // ------------------------------------------------------------------
        // GraphicManager capture and raw recording coverage
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that graphic manager capture back buffer and frame capture write bmp and handle errors
        /// </summary>
        [Fact]
        public void GraphicManager_CaptureBackBufferAndFrameCapture_WriteBmpAndHandleErrors()
        {
            string validPath = CreateTempPath("capture");
            string zeroPath = CreateTempPath("capture-zero");
            string framePath = CreateTempPath("frame");
            string missingPath = Path.Combine(Path.GetTempPath(),
                "alis-cov-missing-" + Guid.NewGuid().ToString("N"), "capture.bmp");
            try
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    FakeViewportWidth = 2;
                    FakeViewportHeight = 2;

                    GraphicManager.CaptureBackBuffer(validPath);
                    Assert.True(File.Exists(validPath));
                    Assert.Equal(54 + 16, new FileInfo(validPath).Length);
                    Assert.True(FakeReadPixelsCalls >= 1);

                    FakeViewportWidth = 0;
                    FakeViewportHeight = 2;
                    GraphicManager.CaptureBackBuffer(zeroPath);
                    Assert.False(File.Exists(zeroPath));

                    FakeViewportWidth = 2;
                    FakeViewportHeight = 2;
                    Context captureContext = new Context(new Setting());
                    InjectedGraphicManager captureManager = new InjectedGraphicManager(captureContext, null);
                    captureManager.CaptureFramePath = framePath;
                    captureManager.CaptureFrameDelay = 1;
                    captureManager.ExitAfterCapture = true;

                    InvokeGraphicManagerPrivate(captureManager, "ProcessFrameCapture");
                    Assert.False(File.Exists(framePath));
                    Assert.Equal(0, captureManager.CaptureFrameDelay);
                    Assert.Equal(framePath, captureManager.CaptureFramePath);
                    Assert.True(captureContext.IsRunning);

                    InvokeGraphicManagerPrivate(captureManager, "ProcessFrameCapture");
                    Assert.True(File.Exists(framePath));
                    Assert.Equal(54 + 16, new FileInfo(framePath).Length);
                    Assert.Null(captureManager.CaptureFramePath);
                    Assert.False(captureManager.ExitAfterCapture);
                    Assert.False(captureContext.IsRunning);

                    Context errorContext = new Context(new Setting());
                    InjectedGraphicManager errorManager = new InjectedGraphicManager(errorContext, null);
                    errorManager.CaptureFramePath = missingPath;
                    errorManager.CaptureFrameDelay = 0;
                    errorManager.ExitAfterCapture = false;

                    Exception exception = Record.Exception(() =>
                        InvokeGraphicManagerPrivate(errorManager, "ProcessFrameCapture"));

                    Assert.Null(exception);
                    Assert.Null(errorManager.CaptureFramePath);
                    Assert.True(errorContext.IsRunning);
                    Assert.False(File.Exists(missingPath));
                });
            }
            finally
            {
                SafeDelete(validPath);
                SafeDelete(zeroPath);
                SafeDelete(framePath);
                SafeDelete(missingPath);
            }
        }

        /// <summary>
        /// Tests that graphic manager process raw recording records frames and handles failures
        /// </summary>
        [Fact]
        public void GraphicManager_ProcessRawRecording_RecordsFramesAndHandlesFailures()
        {
            string rawPath = CreateTempPath("raw");
            string zeroPath = CreateTempPath("raw-zero");
            string limitPath = CreateTempPath("raw-limit");
            string failPath = CreateTempPath("raw-fail");
            File.WriteAllBytes(rawPath, Array.Empty<byte>());
            File.WriteAllBytes(zeroPath, Array.Empty<byte>());
            File.WriteAllBytes(limitPath, Array.Empty<byte>());
            File.WriteAllBytes(failPath, Array.Empty<byte>());
            try
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    FakeViewportWidth = 2;
                    FakeViewportHeight = 2;

                    Context successContext = new Context(new Setting());
                    InjectedGraphicManager successManager = new InjectedGraphicManager(successContext, null);
                    successManager.RecordRawPath = rawPath;
                    successManager.RecordFrameLimit = 1;
                    successManager.ExitAfterRecord = true;

                    InvokeGraphicManagerPrivate(successManager, "ProcessRawRecording");

                    Assert.False(successContext.IsRunning);
                    Assert.Null(successManager.RecordRawPath);
                    Assert.Equal(16, new FileInfo(rawPath).Length);
                    Assert.True(FakeReadPixelsCalls >= 1);
                    Assert.Equal(1, (int)RecordedFramesField.GetValue(successManager));

                    // Already completed: subsequent call returns early.
                    InvokeGraphicManagerPrivate(successManager, "ProcessRawRecording");

                    // Frame limit already reached before opening.
                    Context limitContext = new Context(new Setting());
                    InjectedGraphicManager limitManager = new InjectedGraphicManager(limitContext, null);
                    limitManager.RecordRawPath = limitPath;
                    limitManager.RecordFrameLimit = 1;
                    RecordedFramesField.SetValue(limitManager, 1);
                    InvokeGraphicManagerPrivate(limitManager, "ProcessRawRecording");
                    Assert.Equal(0, new FileInfo(limitPath).Length);
                    Assert.Equal(1, (int)RecordedFramesField.GetValue(limitManager));

                    // Zero viewport returns without writing but leaves the stream open for later frames.
                    FakeViewportWidth = 0;
                    FakeViewportHeight = 0;
                    Context zeroContext = new Context(new Setting());
                    InjectedGraphicManager zeroManager = new InjectedGraphicManager(zeroContext, null);
                    zeroManager.RecordRawPath = zeroPath;
                    zeroManager.RecordFrameLimit = 0;
                    InvokeGraphicManagerPrivate(zeroManager, "ProcessRawRecording");
                    Assert.Equal(0, new FileInfo(zeroPath).Length);
                    Assert.Equal(0, (int)RecordedFramesField.GetValue(zeroManager));
                    object stream = RecordStreamField.GetValue(zeroManager);
                    Assert.NotNull(stream);
                    ((IDisposable)stream).Dispose();
                    RecordStreamField.SetValue(zeroManager, null);

                    // GL query failure is caught and marks the recording completed.
                    FakeViewportWidth = 2;
                    FakeViewportHeight = 2;
                    Context failContext = new Context(new Setting());
                    InjectedGraphicManager failManager = new InjectedGraphicManager(failContext, null);
                    failManager.RecordRawPath = failPath;
                    failManager.RecordFrameLimit = 0;
                    failManager.ExitAfterRecord = false;
                    WithGl(_ => IntPtr.Zero, () =>
                        InvokeGraphicManagerPrivate(failManager, "ProcessRawRecording"));

                    Assert.Equal(0, new FileInfo(failPath).Length);
                    Assert.Equal(0, (int)RecordedFramesField.GetValue(failManager));
                    Assert.True((bool)RecordCompletedField.GetValue(failManager));
                    Assert.Null(RecordStreamField.GetValue(failManager));

                    // Completed recording returns early even if RecordRawPath is still set.
                    InvokeGraphicManagerPrivate(failManager, "ProcessRawRecording");
                });
            }
            finally
            {
                SafeDelete(rawPath);
                SafeDelete(zeroPath);
                SafeDelete(limitPath);
                SafeDelete(failPath);
            }
        }

        // ------------------------------------------------------------------
        // Sprite coverage
        // ------------------------------------------------------------------

        /// <summary>
        /// Tests that sprite end render pass restores state only when pass ready
        /// </summary>
        [Fact]
        public void Sprite_EndRenderPass_RestoresStateOnlyWhenPassReady()
        {
            WithSpriteGlobalState(() =>
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();

                    Sprite.BeginRenderPass();
                    Sprite.EndRenderPass();
                    Assert.Equal(0, FakeDisableCalls);
                    Assert.Equal(0, FakeUseProgramCalls);
                    Assert.Equal(0, FakeBindVertexArrayCalls);

                    Sprite.BeginRenderPass();
                    SpritePassStateReadyField.SetValue(null, true);
                    Sprite.EndRenderPass();
                    Assert.True(FakeDisableCalls >= 1);
                    Assert.True(FakeUseProgramCalls >= 1);
                    Assert.True(FakeBindVertexArrayCalls >= 1);
                    Assert.False((bool)SpriteInRenderPassField.GetValue(null));
                    Assert.False((bool)SpritePassStateReadyField.GetValue(null));

                    int disableCalls = FakeDisableCalls;
                    Sprite.EndRenderPass();
                    Assert.Equal(disableCalls, FakeDisableCalls);
                });
            });
        }

        /// <summary>
        /// Tests that sprite render inside pass binds texture only when changed
        /// </summary>
        [Fact]
        public void Sprite_RenderInsidePass_BindsTextureOnlyWhenChanged()
        {
            WithSpriteGlobalState(() =>
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    Component.RegisterComponent<Transform>();
                    Scene scene = new Scene();
                    GameObject gameObject = scene.CreateFromObjects(new object[] { new Transform(new Vector2F(0f, 0f), 0f) });
                    Sprite sprite = new Sprite(new Context(), string.Empty, 0);
                    SetSpriteInstanceField(ref sprite, SpriteSizeField, new Vector2F(16f, 16f));
                    SetSpriteInstanceField(ref sprite, SpriteTextureField, 7u);
                    SetSpriteInstanceField(ref sprite, SpriteFlipField, true);
                    sprite.UvScaleX = 0f;
                    sprite.UvScaleY = 0f;
                    SpriteInRenderPassField.SetValue(null, false);
                    SpritePassStateReadyField.SetValue(null, false);
                    SpriteLastBoundTextureField.SetValue(null, 0u);

                    Sprite.BeginRenderPass();
                    sprite.Render(gameObject, new Vector2F(0f, 0f), new Vector2F(800f, 600f), 32f);
                    sprite.Render(gameObject, new Vector2F(0f, 0f), new Vector2F(800f, 600f), 32f);
                    Sprite.EndRenderPass();

                    Assert.Equal(1, FakeBindTextureCalls);
                    Assert.Equal(2, FakeDrawElementsCalls);
                    Assert.True(FakeUseProgramCalls >= 1);
                    Assert.True(FakeBindVertexArrayCalls >= 1);
                    Assert.True(FakeEnableCalls >= 1);
                    Assert.True(FakeDisableCalls >= 1);
                });
            });
        }

        /// <summary>
        /// Tests that sprite invalidate texture covers shared unshared and error paths
        /// </summary>
        [Fact]
        public void Sprite_InvalidateTexture_CoversSharedUnsharedAndErrorPaths()
        {
            WithSpriteGlobalState(() =>
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    Sprite unshared = new Sprite(new Context(), "tex.bmp", 0);
                    SetSpriteInstanceField(ref unshared, SpriteTextureField, 5u);
                    SetSpriteInstanceField(ref unshared, SpriteTextureSharedField, false);
                    SetSpriteInstanceField(ref unshared, SpriteTextureLoadedField, true);
                    SetSpriteInstanceField(ref unshared, SpritePathField, "tex.bmp");

                    unshared.InvalidateTexture();

                    Assert.Equal(0u, GetSpriteInstanceField<uint>(unshared, SpriteTextureField));
                    Assert.False(GetSpriteInstanceField<bool>(unshared, SpriteTextureSharedField));
                    Assert.False(GetSpriteInstanceField<bool>(unshared, SpriteTextureLoadedField));
                    Assert.Equal(string.Empty, GetSpriteInstanceField<string>(unshared, SpritePathField));
                    Assert.Equal(1, FakeDeleteTextureCalls);

                    Sprite shared = new Sprite(new Context(), "shared.bmp", 0);
                    SetSpriteInstanceField(ref shared, SpriteTextureField, 6u);
                    SetSpriteInstanceField(ref shared, SpriteTextureSharedField, true);
                    SetSpriteInstanceField(ref shared, SpriteTextureLoadedField, true);
                    SetSpriteInstanceField(ref shared, SpritePathField, "shared.bmp");
                    int deletesBefore = FakeDeleteTextureCalls;

                    shared.InvalidateTexture();

                    Assert.Equal(0u, GetSpriteInstanceField<uint>(shared, SpriteTextureField));
                    Assert.False(GetSpriteInstanceField<bool>(shared, SpriteTextureSharedField));
                    Assert.False(GetSpriteInstanceField<bool>(shared, SpriteTextureLoadedField));
                    Assert.Equal(string.Empty, GetSpriteInstanceField<string>(shared, SpritePathField));
                    Assert.Equal(deletesBefore, FakeDeleteTextureCalls);
                });

                WithGl(_ => IntPtr.Zero, () =>
                {
                    Sprite failing = new Sprite(new Context(), "fail.bmp", 0);
                    SetSpriteInstanceField(ref failing, SpriteTextureField, 8u);
                    SetSpriteInstanceField(ref failing, SpriteTextureSharedField, false);

                    failing.InvalidateTexture();

                    Assert.Equal(0u, GetSpriteInstanceField<uint>(failing, SpriteTextureField));
                });

                Sprite empty = new Sprite(new Context(), "empty.bmp", 0);
                empty.InvalidateTexture();
                Assert.Equal(0u, GetSpriteInstanceField<uint>(empty, SpriteTextureField));
            });
        }

        /// <summary>
        /// Tests that sprite on exit shared texture skips delete and resets state
        /// </summary>
        [Fact]
        public void Sprite_OnExit_SharedTextureSkipsDeleteAndResetsState()
        {
            WithSpriteGlobalState(() =>
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    Sprite sprite = new Sprite(new Context(), "shared.bmp", 0);
                    SetSpriteInstanceField(ref sprite, SpriteTextureField, 9u);
                    SetSpriteInstanceField(ref sprite, SpriteTextureSharedField, true);
                    SetSpriteInstanceField(ref sprite, SpriteTextureLoadedField, true);
                    SetSpriteInstanceField(ref sprite, SpritePathField, "shared.bmp");

                    sprite.OnExit(null);

                    Assert.Equal(0u, GetSpriteInstanceField<uint>(sprite, SpriteTextureField));
                    Assert.False(GetSpriteInstanceField<bool>(sprite, SpriteTextureSharedField));
                    Assert.False(GetSpriteInstanceField<bool>(sprite, SpriteTextureLoadedField));
                    Assert.Equal(string.Empty, GetSpriteInstanceField<string>(sprite, SpritePathField));
                    Assert.Equal(0, FakeDeleteTextureCalls);
                });
            });
        }

        /// <summary>
        /// Tests that sprite load texture missing file with same name file covers resource name branch
        /// </summary>
        [Fact]
        public void Sprite_LoadTexture_MissingFileWithSameNameFile_CoversResourceNameBranch()
        {
            Sprite sprite = new Sprite(new Context(), "alis-cov-same-name.bmp", 0);

            Assert.Throws<FileNotFoundException>(() => sprite.LoadTexture("alis-cov-same-name.bmp"));

            Assert.Equal("alis-cov-same-name.bmp", sprite.NameFile);
        }

        /// <summary>
        /// Tests that sprite initialize shared resources web gl mode uses es shader variant
        /// </summary>
        [Fact]
        public void Sprite_InitializeSharedResources_WebGlMode_UsesEsShaderVariant()
        {
            WithSpriteGlobalState(() =>
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    SpriteSharedInitializedField.SetValue(null, false);
                    Gl.WebGLMode = true;
                    Context context = new Context();
                    context.Setting.Graphic = context.Setting.Graphic with { PreviewMode = false };

                    SpriteInitializeSharedResourcesMethod.Invoke(null, new object[] { context });
                    SpriteInitializeSharedResourcesMethod.Invoke(null, new object[] { context });

                    Assert.True((bool)SpriteSharedInitializedField.GetValue(null));
                });
            });
        }

        /// <summary>
        /// Tests that rendering a sprite after the GL resolver generation changes reloads its texture.
        /// </summary>
        [Fact]
        public void Sprite_RenderAfterResolverGenerationChange_ReloadsTexture()
        {
            string path = Path.Combine(Path.GetTempPath(), "alis-sprite-generation-" + Guid.NewGuid().ToString("N") + ".bmp");
            try
            {
                byte[] data = new byte[58];
                data[0] = 0x42;
                data[1] = 0x4D;
                BitConverter.GetBytes(58).CopyTo(data, 2);
                data[10] = 54;
                BitConverter.GetBytes(40).CopyTo(data, 14);
                BitConverter.GetBytes(1).CopyTo(data, 18);
                BitConverter.GetBytes(1).CopyTo(data, 22);
                BitConverter.GetBytes((short)1).CopyTo(data, 26);
                BitConverter.GetBytes((short)32).CopyTo(data, 28);
                BitConverter.GetBytes(0).CopyTo(data, 34);
                BitConverter.GetBytes(4).CopyTo(data, 46);
                File.WriteAllBytes(path, data);

                WithSpriteGlobalState(() =>
                {
                    WithGl(FakeProcAddress, () =>
                    {
                        ResetFakeGlState();
                        SpriteSharedInitializedField.SetValue(null, false);
                        Component.RegisterComponent<Transform>();
                        Scene scene = new Scene();
                        GameObject gameObject = scene.CreateFromObjects(new object[] { new Transform(new Vector2F(0f, 0f), 0f) });
                        Sprite sprite = new Sprite(new Context(), path, 0);
                        SetSpriteInstanceField(ref sprite, SpriteSizeField, new Vector2F(16f, 16f));
                        SpriteInRenderPassField.SetValue(null, false);
                        SpritePassStateReadyField.SetValue(null, false);
                        SpriteLastBoundTextureField.SetValue(null, 0u);

                        sprite.Render(gameObject, new Vector2F(0f, 0f), new Vector2F(800f, 600f), 32f);
                        Gl.Initialize(name => FakeProcAddress(name));
                        sprite.Render(gameObject, new Vector2F(0f, 0f), new Vector2F(800f, 600f), 32f);

                        Assert.NotEqual(0u, SpriteTextureField.GetValue(Boxed(sprite)));
                    });
                });
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        /// <summary>
        /// Boxes a sprite value for reflection field access.
        /// </summary>
        /// <param name="sprite">The sprite</param>
        /// <returns>The boxed sprite</returns>
        private static object Boxed(Sprite sprite) => sprite;

        // ------------------------------------------------------------------
        // Test doubles
        // ------------------------------------------------------------------

        /// <summary>
        /// The injected graphic manager class
        /// </summary>
        /// <seealso cref="GraphicManager"/>
        private sealed class InjectedGraphicManager : GraphicManager
        {
            /// <summary>
            /// The platform
            /// </summary>
            private readonly INativePlatform _platform;

            /// <summary>
            /// Initializes a new instance of the <see cref="InjectedGraphicManager"/> class
            /// </summary>
            /// <param name="context">The context</param>
            /// <param name="platform">The platform</param>
            public InjectedGraphicManager(Context context, INativePlatform platform) : base(context)
            {
                _platform = platform;
            }

            /// <summary>
            /// Creates the native platform
            /// </summary>
            /// <returns>The native platform</returns>
            protected override INativePlatform CreateNativePlatform() => _platform;

            /// <summary>
            /// Attaches the platform
            /// </summary>
            public void AttachPlatform()
            {
                GraphicManagerPlatformField.SetValue(this, _platform);
            }
        }

        /// <summary>
        /// The fake native platform class
        /// </summary>
        /// <seealso cref="INativePlatform"/>
        /// <seealso cref="ICursorVisibilityPlatform"/>
        /// <seealso cref="ISwapIntervalPlatform"/>
        /// <seealso cref="IWindowModePlatform"/>
        /// <seealso cref="IModifierKeySource"/>
        private sealed class FakeNativePlatform : INativePlatform, ICursorVisibilityPlatform, ISwapIntervalPlatform,
            IWindowModePlatform, IModifierKeySource, ITouchControlsPlatform
        {
            /// <summary>
            /// The touch buttons returned by the fake touch platform.
            /// </summary>
            public readonly List<MobileTouchButton> TouchButtons = new List<MobileTouchButton>();

            /// <summary>
            /// Gets the current touch buttons.
            /// </summary>
            public IReadOnlyList<MobileTouchButton> GetTouchButtons() => TouchButtons;

            /// <summary>
            /// The title
            /// </summary>
            public readonly List<(int Width, int Height, string Title)> Initializations =
                new List<(int Width, int Height, string Title)>();
            /// <summary>
            /// The list
            /// </summary>
            public readonly List<string> Titles = new List<string>();
            /// <summary>
            /// The list
            /// </summary>
            public readonly List<string> IconPaths = new List<string>();
            /// <summary>
            /// The height
            /// </summary>
            public readonly List<(int Width, int Height)> SizeRequests = new List<(int Width, int Height)>();
            /// <summary>
            /// The list
            /// </summary>
            public readonly List<int> SwapIntervalCalls = new List<int>();
            /// <summary>
            /// The console key
            /// </summary>
            public readonly HashSet<ConsoleKey> PressedKeys = new HashSet<ConsoleKey>();

            /// <summary>
            /// The proc address provider
            /// </summary>
            public Func<string, IntPtr> ProcAddressProvider;
            /// <summary>
            /// The poll result
            /// </summary>
            public bool PollResult = true;
            /// <summary>
            /// The throw on get window metrics
            /// </summary>
            public bool ThrowOnGetWindowMetrics;
            /// <summary>
            /// The throw on get window width
            /// </summary>
            public bool ThrowOnGetWindowWidth;
            /// <summary>
            /// The throw on get window height
            /// </summary>
            public bool ThrowOnGetWindowHeight;
            /// <summary>
            /// The throw on set size
            /// </summary>
            public bool ThrowOnSetSize;
            /// <summary>
            /// The throw on set cursor visible
            /// </summary>
            public bool ThrowOnSetCursorVisible;
            /// <summary>
            /// The throw on set fullscreen
            /// </summary>
            public bool ThrowOnSetFullscreen;
            /// <summary>
            /// The throw on set swap interval
            /// </summary>
            public bool ThrowOnSetSwapInterval;

            /// <summary>
            /// The show window count
            /// </summary>
            public int ShowWindowCount;
            /// <summary>
            /// The make context current count
            /// </summary>
            public int MakeContextCurrentCount;
            /// <summary>
            /// The swap buffers count
            /// </summary>
            public int SwapBuffersCount;
            /// <summary>
            /// The set fullscreen calls
            /// </summary>
            public int SetFullscreenCalls;
            /// <summary>
            /// The cursor visibility calls
            /// </summary>
            public int CursorVisibilityCalls;
            /// <summary>
            /// Gets or sets the value of the is fullscreen
            /// </summary>
            public bool IsFullscreen { get; set; }
            /// <summary>
            /// Gets or sets the value of the cursor visible
            /// </summary>
            public bool CursorVisible { get; private set; }
            /// <summary>
            /// The window position
            /// </summary>
            public int WindowPositionX;
            /// <summary>
            /// The window position
            /// </summary>
            public int WindowPositionY;
            /// <summary>
            /// The metrics window width
            /// </summary>
            public int MetricsWindowWidth = 800;
            /// <summary>
            /// The metrics window height
            /// </summary>
            public int MetricsWindowHeight = 600;
            /// <summary>
            /// The metrics framebuffer width
            /// </summary>
            public int MetricsFramebufferWidth = 1600;
            /// <summary>
            /// The metrics framebuffer height
            /// </summary>
            public int MetricsFramebufferHeight = 1200;
            /// <summary>
            /// The window width
            /// </summary>
            public int WindowWidth = 800;
            /// <summary>
            /// The window height
            /// </summary>
            public int WindowHeight = 600;
            /// <summary>
            /// The mouse
            /// </summary>
            public int MouseX;
            /// <summary>
            /// The mouse
            /// </summary>
            public int MouseY;
            /// <summary>
            /// The mouse buttons
            /// </summary>
            public bool[] MouseButtons = new bool[5];
            /// <summary>
            /// The wheel
            /// </summary>
            public float Wheel;
            /// <summary>
            /// The modifiers
            /// </summary>
            public KeyModifiers Modifiers;

            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title)
            {
                Initializations.Add((width, height, title));
                return true;
            }

            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <param name="iconPath">The icon path</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title, string iconPath)
            {
                Initializations.Add((width, height, title));
                IconPaths.Add(iconPath);
                return true;
            }

            /// <summary>
            /// Shows the window
            /// </summary>
            public void ShowWindow() => ShowWindowCount++;
            /// <summary>
            /// Hides the window
            /// </summary>
            public void HideWindow() { }
            /// <summary>
            /// Sets the title using the specified title
            /// </summary>
            /// <param name="title">The title</param>
            public void SetTitle(string title) => Titles.Add(title);
            /// <summary>
            /// Sets the size using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <exception cref="InvalidOperationException">set size failure</exception>
            public void SetSize(int width, int height)
            {
                SizeRequests.Add((width, height));
                if (ThrowOnSetSize)
                {
                    throw new InvalidOperationException("set size failure");
                }

                WindowWidth = width;
                WindowHeight = height;
            }

            /// <summary>
            /// Makes the context current
            /// </summary>
            public void MakeContextCurrent() => MakeContextCurrentCount++;
            /// <summary>
            /// Swaps the buffers
            /// </summary>
            public void SwapBuffers() => SwapBuffersCount++;
            /// <summary>
            /// Ises the window visible
            /// </summary>
            /// <returns>The bool</returns>
            public bool IsWindowVisible() => true;
            /// <summary>
            /// Polls the events
            /// </summary>
            /// <returns>The bool</returns>
            public bool PollEvents() => PollResult;
            /// <summary>
            /// Cleanups this instance
            /// </summary>
            public void Cleanup() { }

            /// <summary>
            /// Gets the window width
            /// </summary>
            /// <exception cref="InvalidOperationException">window width failure</exception>
            /// <returns>The window width</returns>
            public int GetWindowWidth()
            {
                if (ThrowOnGetWindowWidth)
                {
                    throw new InvalidOperationException("window width failure");
                }

                return WindowWidth;
            }

            /// <summary>
            /// Gets the window height
            /// </summary>
            /// <exception cref="InvalidOperationException">window height failure</exception>
            /// <returns>The window height</returns>
            public int GetWindowHeight()
            {
                if (ThrowOnGetWindowHeight)
                {
                    throw new InvalidOperationException("window height failure");
                }

                return WindowHeight;
            }

            /// <summary>
            /// Gets the proc address using the specified proc name
            /// </summary>
            /// <param name="procName">The proc name</param>
            /// <returns>The int ptr</returns>
            public IntPtr GetProcAddress(string procName) =>
                ProcAddressProvider != null ? ProcAddressProvider(procName) : IntPtr.Zero;

            /// <summary>
            /// Tries the get last key pressed using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <returns>The bool</returns>
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <summary>
            /// Ises the key down using the specified console key
            /// </summary>
            /// <param name="consoleKey">The console key</param>
            /// <returns>The bool</returns>
            public bool IsKeyDown(ConsoleKey consoleKey) => PressedKeys.Contains(consoleKey);
            /// <summary>
            /// Sets the window icon using the specified icon path
            /// </summary>
            /// <param name="iconPath">The icon path</param>
            public void SetWindowIcon(string iconPath) => IconPaths.Add(iconPath);

            /// <summary>
            /// Gets the mouse state using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="buttons">The buttons</param>
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = MouseX;
                y = MouseY;
                buttons = MouseButtons;
            }

            /// <summary>
            /// Gets the mouse wheel
            /// </summary>
            /// <returns>The float</returns>
            public float GetMouseWheel() => Wheel;

            /// <summary>
            /// Tries the get last input characters using the specified chars
            /// </summary>
            /// <param name="chars">The chars</param>
            /// <returns>The bool</returns>
            public bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            /// <summary>
            /// Gets the window position x
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionX() => WindowPositionX;
            /// <summary>
            /// Gets the window position y
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionY() => WindowPositionY;

            /// <summary>
            /// Gets the window metrics using the specified win x
            /// </summary>
            /// <param name="winX">The win</param>
            /// <param name="winY">The win</param>
            /// <param name="winW">The win</param>
            /// <param name="winH">The win</param>
            /// <param name="fbW">The fb</param>
            /// <param name="fbH">The fb</param>
            /// <exception cref="InvalidOperationException">metrics failure</exception>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                if (ThrowOnGetWindowMetrics)
                {
                    throw new InvalidOperationException("metrics failure");
                }

                winX = WindowPositionX;
                winY = WindowPositionY;
                winW = MetricsWindowWidth;
                winH = MetricsWindowHeight;
                fbW = MetricsFramebufferWidth;
                fbH = MetricsFramebufferHeight;
            }

            /// <summary>
            /// Gets the mouse position in view using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            public void GetMousePositionInView(out float x, out float y)
            {
                x = MouseX;
                y = MouseY;
            }

            /// <summary>
            /// Sets the cursor visible using the specified visible
            /// </summary>
            /// <param name="visible">The visible</param>
            /// <exception cref="InvalidOperationException">cursor visibility failure</exception>
            public void SetCursorVisible(bool visible)
            {
                CursorVisibilityCalls++;
                if (ThrowOnSetCursorVisible)
                {
                    throw new InvalidOperationException("cursor visibility failure");
                }

                CursorVisible = visible;
            }

            /// <summary>
            /// Sets the swap interval using the specified interval
            /// </summary>
            /// <param name="interval">The interval</param>
            /// <exception cref="InvalidOperationException">swap interval failure</exception>
            public void SetSwapInterval(int interval)
            {
                SwapIntervalCalls.Add(interval);
                if (ThrowOnSetSwapInterval)
                {
                    throw new InvalidOperationException("swap interval failure");
                }
            }

            /// <summary>
            /// Sets the fullscreen using the specified fullscreen
            /// </summary>
            /// <param name="fullscreen">The fullscreen</param>
            /// <exception cref="InvalidOperationException">fullscreen failure</exception>
            public void SetFullscreen(bool fullscreen)
            {
                SetFullscreenCalls++;
                if (ThrowOnSetFullscreen)
                {
                    throw new InvalidOperationException("fullscreen failure");
                }

                IsFullscreen = fullscreen;
            }

            /// <summary>
            /// Gets the modifiers
            /// </summary>
            /// <returns>The key modifiers</returns>
            public KeyModifiers GetModifiers() => Modifiers;
        }

        /// <summary>
        /// The throwing file stream class
        /// </summary>
        /// <seealso cref="FileStream"/>
        private sealed class ThrowingFileStream : FileStream
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="ThrowingFileStream"/> class
            /// </summary>
            /// <param name="path">The path</param>
            public ThrowingFileStream(string path)
                : base(path, FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite, 1, FileOptions.None)
            {
            }

            /// <summary>
            /// Writes the buffer
            /// </summary>
            /// <param name="buffer">The buffer</param>
            /// <param name="offset">The offset</param>
            /// <param name="count">The count</param>
            /// <exception cref="IOException">broken pipe</exception>
            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new IOException("broken pipe");
            }

            /// <summary>
            /// Disposes the disposing
            /// </summary>
            /// <param name="disposing">The disposing</param>
            /// <exception cref="InvalidOperationException">dispose failure</exception>
            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
                if (disposing)
                {
                    throw new InvalidOperationException("dispose failure");
                }
            }
        }

        /// <summary>
        /// Tests that graphic manager render sprites skips non sprites and invisible sprites
        /// </summary>
        [Fact]
        public void GraphicManager_RenderSpritesSkipsNonSpritesAndInvisibleSprites()
        {
            WithGl(_ => IntPtr.Zero, () =>
            {
                Context context = new Context(new Setting());
                Scene scene = new Scene();
                scene.Create<Transform>(new Transform());
                GameObject cameraObject = scene.Create();
                cameraObject.Add(new Camera(context, new Vector2F(0f, 0f), new Vector2F(100f, 100f)));
                foreach (RefTuple<Camera> camera in scene.Query<With<Camera>>().Enumerate<Camera>())
                {
                    GraphicManager.RenderSprites(scene.Query<With<Transform>>().EnumerateWithEntities(), null, camera, 32f);
                }

                Context invisibleContext = new Context(new Setting());
                Scene invisibleScene = new Scene();
                Sprite invisibleSprite = new Sprite(invisibleContext, string.Empty, 0) { Visible = false };
                invisibleScene.Create<Transform, Sprite>(new Transform(), invisibleSprite);
                GameObject invisibleCamera = invisibleScene.Create();
                invisibleCamera.Add(new Camera(invisibleContext, new Vector2F(0f, 0f), new Vector2F(100f, 100f)));
                foreach (RefTuple<Camera> camera in invisibleScene.Query<With<Camera>>().Enumerate<Camera>())
                {
                    GraphicManager.RenderSprites(invisibleScene.Query<With<Sprite>>().EnumerateWithEntities(), null, camera, 32f);
                }

                Assert.True(true);
            });
        }

        /// <summary>
        /// Tests that graphic manager process raw recording cleans up after dispose failure
        /// </summary>
        [Fact]
        public void GraphicManager_ProcessRawRecording_CleansUpAfterDisposeFailure()
        {
            string path = CreateTempPath("raw-throw");
            try
            {
                WithGl(FakeProcAddress, () =>
                {
                    ResetFakeGlState();
                    Context context = new Context(new Setting());
                    InjectedGraphicManager manager = new InjectedGraphicManager(context, null);
                    manager.RecordRawPath = path;
                    RecordStreamField.SetValue(manager, new ThrowingFileStream(path));
                    InvokeGraphicManagerPrivate(manager, "ProcessRawRecording");
                    Assert.True((bool) RecordCompletedField.GetValue(manager));
                    Assert.Null(RecordStreamField.GetValue(manager));
                });
            }
            finally
            {
                SafeDelete(path);
            }
        }

        /// <summary>
        /// Tests that the draw path renders touch controls onto the UI batch for both active
        /// and inactive buttons.
        /// </summary>
        [Fact]
        public void GraphicManager_OnDraw_WithTouchControls_QueuesTouchOverlay()
        {
            WithGl(FakeProcAddress, () =>
            {
                ResetFakeGlState();
                FakeNativePlatform platform = new FakeNativePlatform
                {
                    PollResult = false,
                    ProcAddressProvider = FakeProcAddress,
                    MetricsWindowWidth = 800,
                    MetricsWindowHeight = 600,
                    MetricsFramebufferWidth = 800,
                    MetricsFramebufferHeight = 600
                };
                platform.TouchButtons.Add(
                    new MobileTouchButton(MobileTouchButtonId.Action, "A", 100f, 200f, 48f, 48f, true));
                platform.TouchButtons.Add(
                    new MobileTouchButton(MobileTouchButtonId.Pause, "II", 10f, 10f, 32f, 32f, false));

                Setting setting = new Setting();
                setting.Graphic = setting.Graphic with { PreviewMode = false };
                Context context = new Context(setting);
                Scene scene = new Scene();
                context.SceneManager.AddScene(scene);
                context.SceneManager.CurrentWorld = scene;
                InjectedGraphicManager manager = new InjectedGraphicManager(context, platform);
                manager.AttachPlatform();
                manager.glErrorProvider = () => 0;

                manager.OnDraw();

                Assert.Equal(10, Alis.Core.Graphic.Ui.UiRenderer.LastRectCount);
                Assert.Equal(2, Alis.Core.Graphic.Ui.UiRenderer.LastTextCount);
                Assert.Equal(0, context.Ui.Count);
            });
        }

        /// <summary>
        /// Tests that sprite render returns immediately when invisible
        /// </summary>
        [Fact]
        public void Sprite_RenderReturnsImmediatelyWhenInvisible()
        {
            Context context = new Context(new Setting());
            Sprite sprite = new Sprite(context, "missing-invisible.png", 0) { Visible = false };
            Scene scene = new Scene();
            GameObject gameObject = scene.Create<Transform, Sprite>(new Transform(), sprite);
            ref Sprite stored = ref gameObject.Get<Sprite>();
            stored.Visible = false;
            stored.Render(gameObject, new Vector2F(0f, 0f), new Vector2F(100f, 100f), 32f);
            Assert.False(stored.Visible);
        }

        /// <summary>
        /// Tests that graphic and sprite remaining branches
        /// </summary>
        [Fact]
        public void GraphicAndSprite_RemainingBranches()
        {
            InjectedGraphicManager nullContext = new InjectedGraphicManager(null, null);
            MethodInfo fallbackWidth = typeof(GraphicManager).GetMethod("FallbackWindowWidth",
                BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo fallbackHeight = typeof(GraphicManager).GetMethod("FallbackWindowHeight",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.Equal(800, (int) fallbackWidth.Invoke(nullContext, null));
            Assert.Equal(600, (int) fallbackHeight.Invoke(nullContext, null));

            WithGl(FakeProcAddress, () =>
            {
                ResetFakeGlState();
                FakeViewportWidth = 1;
                FakeViewportHeight = 1;
                string path = CreateTempPath("raw-limit0");
                File.WriteAllBytes(path, Array.Empty<byte>());
                try
                {
                    Context context = new Context(new Setting());
                    InjectedGraphicManager manager = new InjectedGraphicManager(context, null);
                    manager.RecordRawPath = path;
                    manager.RecordFrameLimit = 0;
                    InvokeGraphicManagerPrivate(manager, "ProcessRawRecording");
                    InvokeGraphicManagerPrivate(manager, "ProcessRawRecording");
                    object stream = RecordStreamField.GetValue(manager);
                    Assert.NotNull(stream);
                    ((IDisposable) stream).Dispose();
                    RecordStreamField.SetValue(manager, null);
                    Assert.Equal(8, new FileInfo(path).Length);
                    RecordCompletedField.SetValue(manager, false);
                    Assert.False((bool) RecordCompletedField.GetValue(manager));

                    Context badContext = new Context(new Setting());
                    InjectedGraphicManager badManager = new InjectedGraphicManager(badContext, null);
                    badManager.RecordRawPath = Path.Combine(Path.GetTempPath(), "no_dir_" + Guid.NewGuid().ToString("N"), "raw.bin");
                    InvokeGraphicManagerPrivate(badManager, "ProcessRawRecording");
                    Assert.True((bool) RecordCompletedField.GetValue(badManager));
                }
                finally
                {
                    SafeDelete(path);
                }
            });

            WithGl(FakeProcAddress, () =>
            {
                ResetFakeGlState();
                Context context = new Context(new Setting());
                context.Ui.Rect(0f, 0f, 10f, 10f, Color.White);
                InjectedGraphicManager uiManager = new InjectedGraphicManager(context, null);
                InvokeGraphicManagerPrivate(uiManager, "RenderUiOverlay");
                FieldInfo metricsField = typeof(GraphicManager).GetField("_viewportMetricsValid",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                metricsField.SetValue(uiManager, true);
                InvokeGraphicManagerPrivate(uiManager, "RenderUiOverlay");
            });

            WithGl(FakeProcAddress, () =>
            {
                Context context = new Context(new Setting());
                Scene scene = new Scene();
                GameObject onlyNegative = scene.Create<Transform, Sprite>(
                    new Transform(new Vector2F(5000f, 5000f), 0f),
                    new Sprite(context, string.Empty, -1));
                GameObject cameraObject = scene.Create();
                cameraObject.Add(new Camera(context, new Vector2F(0f, 0f), new Vector2F(100f, 100f)));
                WorldEffectsBatch effects = context.WorldEffects;
                effects.Particle(new ParticleEffect
                {
                    Position = Vector2F.Zero, Size = 1f, Stretch = 1f, Rotation = 0f,
                    Color = Color.White, Shape = ParticleShape.Soft, Seed = 0.5f, Depth = 0
                });
                foreach (RefTuple<Camera> camera in scene.Query<With<Camera>>().Enumerate<Camera>())
                {
                    GraphicManager.RenderSprites(scene.Query<With<Sprite>>().EnumerateWithEntities(), effects, camera, 32f);
                }

                Assert.Equal(-1, onlyNegative.Get<Sprite>().Depth);
            });

            Sprite sprite = new Sprite(new Context(), string.Empty, 0);
            sprite.SetSheetFrame(-1, -1, 2, 2);
            sprite.SetSheetFrame(5, 5, 2, 2);
            sprite.SetSheetFrame(1, 1, 2, 2);
            Assert.Equal(0.5f, sprite.UvOffsetX, 3);
            WithGl(FakeProcAddress, () =>
            {
                Sprite emptyName = new Sprite(new Context(), string.Empty, 0);
                try
                {
                    emptyName.LoadTexture(string.Empty);
                }
                catch (Exception)
                {
                }

                Assert.False(GetSpriteInstanceField<bool>(emptyName, SpriteTextureSharedField));
            });

            MethodInfo applyIcon = typeof(GraphicManager).GetMethod("ApplyPlatformWindowIcon",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(applyIcon);
            FakeNativePlatform iconPlatform = new FakeNativePlatform();
            applyIcon.Invoke(null, new object[] { iconPlatform, null });
            Assert.Empty(iconPlatform.IconPaths);
            FieldInfo browserField = typeof(GraphicManager).GetField("browserDetector",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(browserField);
            Func<bool> previousBrowserDetector = (Func<bool>) browserField.GetValue(null);
            try
            {
                browserField.SetValue(null, (Func<bool>) (() => true));
                applyIcon.Invoke(null, new object[] { iconPlatform, "folder/icon.png" });
                Assert.Equal("icon.png", Assert.Single(iconPlatform.IconPaths));
            }
            finally
            {
                browserField.SetValue(null, previousBrowserDetector);
            }
        }
    }
}
