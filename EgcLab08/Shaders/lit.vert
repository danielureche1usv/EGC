#version 330 core

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;
layout (location = 2) in vec2 aUV;
layout (location = 3) in vec3 aNormal;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat3 uNormalMatrix;
uniform vec4 uTint;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec3 vColor;

void main()
{
    vec3 P = vec3(uModel * vec4(aPosition, 1.0));
    vec3 N = normalize(uNormalMatrix * aNormal);
    vec3 base = aColor * uTint.rgb;

    vec3 L = normalize(uLightPos - P);
    float diffuse = max(dot(N, L), 0.0);
    vec3 color = uKa * base + uKd * diffuse * base * uLightColor;

    if (diffuse > 0.0)
    {
        vec3 V = normalize(uViewPos - P);
        vec3 R = reflect(-L, N);
        float specular = pow(max(dot(R, V), 0.0), uShininess);
        color += uKs * specular * uLightColor;
    }

    vColor = color;
    gl_Position = uProjection * uView * vec4(P, 1.0);
}
