#version 100

precision mediump float;

varying vec2 fragTexCoord;
varying vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 resolution;
uniform float time;

float random(vec2 point)
{
    return fract(sin(dot(point, vec2(12.9898, 78.233))) * 43758.5453);
}

void main()
{
    vec2 uv = fragTexCoord;
    vec2 center = uv - 0.5;
    float distanceFromCenter = length(center);

    float shimmer = sin(time * 0.25) * 0.0008;
    uv += vec2(
        shimmer * sin(uv.y * 18.0 + time * 0.35),
        shimmer * 0.35 * cos(uv.x * 14.0 + time * 0.28));

    vec3 scene = texture2D(texture0, uv).rgb;

    vec3 warmTint = vec3(1.035, 0.985, 0.88);
    scene *= warmTint;

    float vignette = smoothstep(
        0.72,
        0.22,
        distanceFromCenter);
    scene *= mix(0.74, 1.0, vignette);

    float noise = random(floor(uv * resolution) + time);
    scene += (noise - 0.5) * 0.018;

    scene = (scene - 0.5) * 1.035 + 0.5;
    scene = mix(scene, vec3(dot(scene, vec3(0.299, 0.587, 0.114))), 0.055);

    gl_FragColor = vec4(scene, 1.0) * fragColor;
}
