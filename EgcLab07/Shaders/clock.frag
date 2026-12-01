#version 330 core

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uHourAngle;
uniform float uMinuteAngle;
uniform float uSecondAngle;
uniform float uNight;
uniform float uRimWidth;
uniform float uHandWidth;
uniform vec3 uFaceDay;
uniform vec3 uFaceNight;
uniform vec3 uInkDay;
uniform vec3 uInkNight;
uniform vec3 uRimColor;
uniform vec3 uSecondColor;

out vec4 FragColor;

const float PI = 3.14159265;
const float FaceRadius = 0.95;

float sdSegment(vec2 p, vec2 a, vec2 b)
{
    vec2 pa = p - a;
    vec2 ba = b - a;
    float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
    return length(pa - ba * h);
}

float pixel;

float fill(float d)
{
    return 1.0 - smoothstep(-pixel, pixel, d);
}

vec2 direction(float angle)
{
    return vec2(sin(angle), cos(angle));
}

float hand(vec2 p, float angle, float tail, float len, float width)
{
    vec2 dir = direction(angle);
    return fill(sdSegment(p, -dir * tail, dir * len) - width);
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec2 p = (vUV - 0.5) * 2.0;
    float r = length(p);
    pixel = max(length(fwidth(p)) * 0.75, 1e-4);

    float face = fill(r - FaceRadius);

    vec3 faceColor = mix(uFaceDay, uFaceNight, uNight);
    vec3 ink = mix(uInkDay, uInkNight, uNight);
    vec3 color = faceColor;

    float rimInner = FaceRadius - uRimWidth;
    float rim = 1.0 - fill(r - rimInner);
    color = mix(color, uRimColor, rim);

    float step60 = 2.0 * PI / 60.0;
    float a = atan(p.x, p.y);
    float k = floor(a / step60 + 0.5);
    float isHour = 1.0 - step(0.5, mod(mod(k, 60.0), 5.0));
    float outer = rimInner - 0.03;
    float inner = outer - mix(0.07, 0.16, isHour);
    float tickWidth = mix(0.006, 0.02, isHour);
    vec2 tickDir = direction(k * step60);
    float tick = fill(sdSegment(p, tickDir * inner, tickDir * outer) - tickWidth);
    color = mix(color, ink, tick);

    float hourHand = hand(p, uHourAngle, 0.08, 0.5, 0.032 * uHandWidth);
    float minuteHand = hand(p, uMinuteAngle, 0.1, 0.74, 0.022 * uHandWidth);
    float secondHand = hand(p, uSecondAngle, 0.18, 0.82, 0.007 * uHandWidth);
    float cap = fill(r - 0.045);

    color = mix(color, ink, hourHand);
    color = mix(color, ink, minuteHand);
    color = mix(color, uSecondColor, max(secondHand, cap));

    FragColor = vec4(color * vColor, face);
}
