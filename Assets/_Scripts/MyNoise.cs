using UnityEngine;

public static class MyNoise
{
    public static float RemapValue(float value, float initialMin, float initialMax, float outputMin, float outputMax)
    {
        return outputMin + (value - initialMin) * (outputMax - outputMin) / (initialMax - initialMin);
    }

    public static float RemapValue01(float value, float outputMin, float outputMax)
    {
        return outputMin + (value - 0) * (outputMax - outputMin) / (1 - 0);
    }

    public static int RemapValue01ToInt(float value, float outputMin, float outputMax)
    {
        return (int)RemapValue01(value, outputMin, outputMax);
    }

    ///This shapes the noise curve — in other words, it exaggerates or flattens the noise.
    ///redistributionModifier scales the noise up or down before shaping.
    ///exponent determines how sharply high or low values are emphasized.
    ///Example:
    ///If exponent > 1, low values get pushed lower to make sharper mountains.
    ///If exponent < 1, everything becomes smoother and flatter.
    public static float Redistribution(float noise, NoiseSettings settings)
    {
        return Mathf.Pow(noise * settings.redistributionModifier, settings.exponent);
    }

    ///Each octave adds more detail to the noise pattern:
    ///frequency controls how often the pattern repeats(higher = finer details).
    ///amplitude controls how strong each octave is (lower = subtler impact).
    ///persistance controls how much amplitude decreases per octave(usually around 0.5f).
    ///noiseZoom scales the entire noise space(lower = smoother terrain).
    ///The amplitudeSum normalization ensures the final result stays in [0, 1].
    public static float OctavePerlin(float x, float z, NoiseSettings settings)
    {
        x *= settings.noiseZoom;
        z *= settings.noiseZoom;
        x += settings.noiseZoom;
        z += settings.noiseZoom;

        //function from: https://adrianb.io/2014/08/09/perlinnoise.html
        float total = 0;
        float frequency = 1;
        float amplitude = 1;
        float amplitudeSum = 0; // Used for normalizing result to 0.0 - 1.0 range
        for (int i = 0; i < settings.octaves; i++)
        {
            float perlin2D = Mathf.PerlinNoise((settings.offset.x + settings.worldOffset.x + x) * frequency,
                (settings.offset.y + settings.worldOffset.y + z) * frequency) * amplitude;
            //perlin2D = Perlin.Noise((settings.offset.x + settings.worldOffset.x + x) * frequency,
            //    (settings.offset.y + settings.worldOffset.y + z) * frequency) * amplitude;

            total += perlin2D;

            amplitudeSum += amplitude;

            amplitude *= settings.persistance;
            frequency *= 2;
        }
        return total / amplitudeSum;
    }

    public static float OctavePerlin3D(float x, float y, float z, NoiseSettings settings)
    {
        x *= settings.noiseZoom;
        y *= settings.noiseZoom;
        z *= settings.noiseZoom;

        //return (Perlin.Noise(x, y, z));

        x += settings.noiseZoom;
        y += settings.noiseZoom;
        z += settings.noiseZoom;

        float total = 0f;
        float frequency = 1f;
        float amplitude = 1f;
        float amplitudeSum = 0f;

        for (int i = 0; i < settings.octaves; i++)
        {
            // Use independent offsets for each axis combination to avoid planar repetition
            float xy = Mathf.PerlinNoise(
                (x + settings.offset.x + settings.worldOffset.x) * frequency,
                (y + settings.offset.y + settings.worldOffset.y) * frequency);

            float yz = Mathf.PerlinNoise(
                (y + settings.offset.x + settings.worldOffset.x) * frequency,
                (z + settings.offset.y + settings.worldOffset.y) * frequency);

            float xz = Mathf.PerlinNoise(
                (x + settings.offset.x + settings.worldOffset.x) * frequency,
                (z + settings.offset.y + settings.worldOffset.y) * frequency);

            // Combine with unique offsets to breaks long straight walls
            float perlin3D = (xy + yz + xz) / 3f;

            total += perlin3D * amplitude;
            amplitudeSum += amplitude;

            amplitude *= settings.persistance;
            frequency *= 2f;
        }

        // Optional redistribution for shaping the result
        //noiseValue = Redistribution(noiseValue, settings);

        return total / amplitudeSum;
    }

}
