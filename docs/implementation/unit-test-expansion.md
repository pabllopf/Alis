# Unit Test Expansion to 60,000+ Tests

The suite was expanded with explicit, individually discovered xUnit cases for previously untested
edge conditions. Every case is declared as a concrete `InlineData` row or dedicated test method;
no runtime-generated test discovery (`MemberData`/`ClassData`) or placeholder assertions are used.

## New coverage areas

- `VectorMathCaseMatrixTests` (Core.Aspect.Math): signed, fractional, large and tiny component
  combinations for Vector2F/Vector3F operations, dot/cross products, interpolation, clamping,
  reflection, magnitudes, quaternions, helper functions and rectangle contains checks.
- `MatrixTransformCaseMatrixTests` (Core.Aspect.Math): affine Matrix3X2 composition, determinant
  and scaling; Matrix4X4 indexer validation, translations, rotations and multiplication;
  Matrix2X2/Matrix3X3 solve and inverse paths; quaternion vector rotations.
- `SoftwareRenderingCaseMatrixTests` (Core.Graphic): packed RGBA conversion/clamping/equality,
  solid software textures, framebuffer clear/click/resize validation, source-over alpha blending,
  clipped rectangles/circles/rotated rectangles, lines, textured sprites with flips/filters and
  color grading.
- `GraphicsOptionsEffectsCaseMatrixTests` (Core.Graphic): GraphicsRenderOptions normalization for
  every numeric/enum property including NaN/infinity, presets, fullscreen setter, render size
  resolution, clone/copy; particle emission limits/density/scales/update expiry; world effect
  batching and shadow/particle validation.
- `EngineGeometryCaseMatrixTests` (Engine2D): Bounds2D containment/intersection/merge/expansion,
  SceneGeometry rotation/world transforms/bounds/hit tests/polygons/sprite UVs, SceneTextLayout
  measurement/truncation/alignment, SceneAssetReferences path matching, EditorIcons mapping,
  render-order sorting and custom component property operations.
- `PhysicMathCaseMatrixTests` (Physic): AABB containment/overlap/point interior/union/properties
  and invalid bounds, Mat22/Mat33 linear solves and inverses, FixedArray indexers and bounds
  exceptions, point-to-segment distance, segment intersections and polygon area/centroid checks.
- `JsonAndLocalizationCaseMatrixTests` (Data): escape detection and unescaping across standard,
  Unicode and malformed sequences; parser handling of strings, primitives, nested raw JSON,
  whitespace and string-dictionary filtering; language-code normalization.
- `VectorMatrixShapeExtendedCaseMatrixTests` (Core.Aspect.Math): affine and quaternion vector
  transforms, normal transforms, reflections, clamping, square roots, normalization, cross/dot
  products and lengths, Vector4F indexing, quaternion negation/equality, Matrix2X2/3X2/4X4
  arithmetic and factories, rectangle containment grids and color byte construction.
- `CustomMathFHelperExtendedCaseMatrixTests` (Core.Aspect.Math): CustomMathF clamp/min/max/abs,
  half-up rounding, exponentiation and Newton square roots over broad numeric grids; Helper
  clamp, lerp extrapolation, distances, min/max, barycentric weights, Catmull-Rom and Hermite
  splines, smooth-step, angle conversions, angle wrapping and power-of-two detection.

## Regression fixes

- Moved the macOS startup hook types for the SFML, GLFW and Core.Graphic test hosts into the
  global namespace so `DOTNET_STARTUP_HOOKS` can resolve `StartupHook`.
- Updated generator catalog expectations for the test namespaces moved by the test reorganisation.

## Verification

- Full solution suite: 70 test projects, **60,409 passed**, **0 failed**, 648 skipped
  (61,057 total tests discovered).
