using System;
using System.Drawing;
using System.Windows.Forms;
using OpenTK;
using OpenTK.Graphics.OpenGL;

namespace OpenTK_winforms_z02
{
    public partial class Form1 : Form
    {

        // --- Camera si Control Mouse ---
        private int eyePosX = 100, eyePosY = 100, eyePosZ = 50; // Pozitia camerei initiala in spatiul 3D (gluLookAt)
        private Point mousePos; // Pozitia curenta a mouse-ului pentru calculul miscarii (deltaX, deltaY)
        private float camDepth = 1.04f; // Distanta dintre camera si scena (zoom level)

        // Status control pentru rotatia camerei
        private bool statusControlMouse2D; // Activeaza rotatia doar pe axa Y (stanga-dreapta) - rotatie 2D simpla
        private bool statusControlMouse3D; // Activeaza rotatia pe axele X si Y (miscare libera 3D)
        private bool statusMouseDown; // Devine true cand mouse-ul este apasat - pentru drag rotation
        private bool statusControlAxe = true; // Daca este true, deseneaza axele de coordonate X, Y, Z in scena

        // --- Cube control ---
        private string statusCube = "OFF"; // Controleaza daca cubul este ON sau OFF (vizibil sau nu)

        // --- Lumini generale ---
        private bool lightON = true; // Activeaza sau dezactiveaza sistemul de iluminare OpenGL (GL_LIGHTING)

        // --- Light source 0 ---
        private bool lightON_0 = true; // Activeaza sau dezactiveaza sursa de lumina 0
        private float[] valuesAmbient0 = { 0.2f, 0.2f, 0.2f, 1.0f }; // Componenta ambientala a luminii 0 (lumina slaba, difuza generala)
        private float[] valuesPosition0 = { 0.0f, 0.0f, 0.0f, 1.0f }; // Pozitia luminii 0 in spatiu (folosita ca marker rosu)

        // --- Light source 1 ---
        private bool lightON_1 = true; // Activeaza sau dezactiveaza sursa de lumina 1
        private float[] valuesDiffuse1 = { 1.0f, 1.0f, 0.8f, 1.0f }; // Componenta difuza (lumina realista care se imprastie pe suprafete)
        private float[] valuesPosition1 = { 0.0f, 0.0f, 0.0f, 1.0f }; // Pozitia luminii 1 in spatiu (folosita ca marker galben)

        // --- Light source 2 ---
        private bool lightON_2 = true; // Activeaza sau dezactiveaza sursa de lumina 2
        private float[] valuesSpecular2 = { 1.0f, 1.0f, 1.0f, 1.0f }; // Componenta speculara (reflexii puternice, luciu)
        private float[] valuesPosition2 = { 0.0f, 0.0f, 0.0f, 1.0f }; // Pozitia luminii 2 in spatiu (folosita ca marker albastru)

        // --- Constanta culoare ---
        private float[] zeroColor = { 0.0f, 0.0f, 0.0f, 1.0f }; // Utilizata pentru dezactivare culoare (lumina OFF) sau reset


     
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Setari initiale GUI
            numericXeye.Value = eyePosX;
            numericYeye.Value = eyePosY;
            numericZeye.Value = eyePosZ;
            numericCameraDepth.Value = (int)camDepth;

            // --- CONFIGURARE RANGE TRACKBARS ---
            SetupTrackBar(trackLight0PositionX);
            SetupTrackBar(trackLight0PositionY);
            SetupTrackBar(trackLight0PositionZ);
            SetupTrackBar(trackBar3);
            SetupTrackBar(trackBar2);
            SetupTrackBar(trackBar1);
            SetupTrackBar(trackBar6);
            SetupTrackBar(trackBar5);
            SetupTrackBar(trackBar4);


            // Sursa 0 (Ambientala - Rosu) -> Spate stanga
            trackLight0PositionX.Value = -50;
            trackLight0PositionY.Value = 50;
            trackLight0PositionZ.Value = -50;

            // Sursa 1 (Difuza - Galben) -> Dreapta fata (Soare)
            trackBar3.Value = 60;  // X
            trackBar2.Value = 50;  // Y
            trackBar1.Value = 60;  // Z

            // Sursa 2 (Speculara - Albastru) -> Stanga sus (Reflexie)
            trackBar6.Value = -40; // X
            trackBar5.Value = 80;  // Y (foarte sus)
            trackBar4.Value = 40;  // Z

            UpdateLightsFromTrackbars();
        }


        private void SetupTrackBar(TrackBar tb)
        {
            tb.Minimum = -150;     // Valoarea minima permisa pentru TrackBar (limita de jos)
            tb.Maximum = 150;      // Valoarea maxima permisa pentru TrackBar (limita de sus)
            tb.TickFrequency = 10; // Distanta intre liniile de pe scala TrackBar-ului (pasul vizual)
            tb.SmallChange = 5;    // Cat se modifica valoarea cand apasam sagetile sau tastele
            tb.LargeChange = 20;   // Cat se modifica valoarea cand tragem cursorul cu mouse-ul sau folosim PageUp/PageDown
        }


        private void UpdateLightsFromTrackbars()
        {
            // Sursa 0
            valuesPosition0[0] = trackLight0PositionX.Value;
            valuesPosition0[1] = trackLight0PositionY.Value;
            valuesPosition0[2] = trackLight0PositionZ.Value;

            // Sursa 1
            valuesPosition1[0] = trackBar3.Value;
            valuesPosition1[1] = trackBar2.Value;
            valuesPosition1[2] = trackBar1.Value;

            // Sursa 2
            valuesPosition2[0] = trackBar6.Value;
            valuesPosition2[1] = trackBar5.Value;
            valuesPosition2[2] = trackBar4.Value;
        }

        private void GlControl1_Paint(object sender, PaintEventArgs e)
        {
            // Curata buffer-ul de culoare si de adancime (pregateste scena pentru redraw)
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            // Seteaza culoarea de fundal (gri inchis)
            GL.ClearColor(0.15f, 0.15f, 0.15f, 1.0f);

            // Creeaza matricea de perspectiva (fov, aspect ratio, near, far)
            Matrix4 perspective = Matrix4.CreatePerspectiveFieldOfView(camDepth, 4 / 3f, 1, 10000);

            // Creeaza matricea de vizualizare (pozitia camerei, tinta, sus)
            Matrix4 lookat = Matrix4.LookAt(eyePosX, eyePosY, eyePosZ, 0, 0, 0, 0, 1, 0);

            // Seteaza matricea de proiectie
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadIdentity();
            GL.LoadMatrix(ref perspective);

            // Seteaza matricea de modelview
            GL.MatrixMode(MatrixMode.Modelview);
            GL.LoadIdentity();
            GL.LoadMatrix(ref lookat);

            // Seteaza viewport-ul la dimensiunea controlului GL
            GL.Viewport(0, 0, GlControl1.Width, GlControl1.Height);

            // Activeaza testul de adancime (z-buffer)
            GL.Enable(EnableCap.DepthTest);

            // Normalizeaza vectorii de normal pentru iluminare corecta
            GL.Enable(EnableCap.Normalize);

            // Seteaza modelul de iluminare pentru vizualizator local
            GL.LightModel(LightModelParameter.LightModelLocalViewer, 1.0f);

            // Daca iluminarea este activa
            if (lightON)
            {
                GL.Enable(EnableCap.Lighting);           // Activeaza iluminarea
                GL.Enable(EnableCap.ColorMaterial);      // Activeaza colorarea materialelor
                GL.ColorMaterial(MaterialFace.Front, ColorMaterialParameter.AmbientAndDiffuse); // Foloseste culoarea pentru ambient si difuz

                // --- Sursa 0 (Ambient) ---
                if (lightON_0)
                {
                    GL.Enable(EnableCap.Light0);                     // Activeaza Light0
                    GL.Light(LightName.Light0, LightParameter.Position, valuesPosition0); // Seteaza pozitia
                    GL.Light(LightName.Light0, LightParameter.Ambient, valuesAmbient0);  // Seteaza ambientala
                    GL.Light(LightName.Light0, LightParameter.Diffuse, zeroColor);       // Fara difuza
                    GL.Light(LightName.Light0, LightParameter.Specular, zeroColor);      // Fara speculara
                    DeseneazaMarkerLumina(valuesPosition0, Color.Red);                   // Deseneaza marker rosu
                }
                else GL.Disable(EnableCap.Light0); // Dezactiveaza Light0 daca e OFF

                // --- Sursa 1 (Difuza) ---
                if (lightON_1)
                {
                    GL.Enable(EnableCap.Light1);                     // Activeaza Light1
                    GL.Light(LightName.Light1, LightParameter.Position, valuesPosition1); // Seteaza pozitia
                    GL.Light(LightName.Light1, LightParameter.Diffuse, valuesDiffuse1);   // Seteaza culoarea difuza
                    GL.Light(LightName.Light1, LightParameter.Ambient, zeroColor);        // Fara ambientala
                    GL.Light(LightName.Light1, LightParameter.Specular, new float[] { 0.2f, 0.2f, 0.2f, 1.0f }); // Speculara slaba
                    DeseneazaMarkerLumina(valuesPosition1, Color.Yellow);                  // Deseneaza marker galben
                }
                else GL.Disable(EnableCap.Light1); // Dezactiveaza Light1 daca e OFF

                // --- Sursa 2 (Speculara) ---
                if (lightON_2)
                {
                    GL.Enable(EnableCap.Light2);                     // Activeaza Light2
                    GL.Light(LightName.Light2, LightParameter.Position, valuesPosition2); // Seteaza pozitia
                    GL.Light(LightName.Light2, LightParameter.Specular, valuesSpecular2); // Seteaza speculara
                    GL.Light(LightName.Light2, LightParameter.Ambient, zeroColor);        // Fara ambientala
                    GL.Light(LightName.Light2, LightParameter.Diffuse, new float[] { 0.1f, 0.1f, 0.1f, 1.0f }); // Difuza slaba
                    DeseneazaMarkerLumina(valuesPosition2, Color.DeepSkyBlue);            // Deseneaza marker albastru
                }
                else GL.Disable(EnableCap.Light2); // Dezactiveaza Light2 daca e OFF
            }
            else
            {
                GL.Disable(EnableCap.Lighting); // Daca iluminarea e OFF, dezactiveaza tot
            }

            // --- Rotatie mouse ---
            if (statusControlMouse2D) GL.Rotate(mousePos.X, 0, 1, 0); // Rotire pe Y (2D)
            if (statusControlMouse3D) GL.Rotate(mousePos.X, 0, 1, 1); // Rotire libera 3D (XY)

            // Daca axele sunt vizibile, le deseneaza
            if (statusControlAxe) DeseneazaAxe();

            // --- Desenare cub ---
            GL.Material(MaterialFace.Front, MaterialParameter.Specular, new float[] { 1.0f, 1.0f, 1.0f, 1.0f }); // Seteaza speculara cubului
            GL.Material(MaterialFace.Front, MaterialParameter.Shininess, 40.0f);                               // Seteaza stralucirea

            if (statusCube == "QUADS" || statusCube == "TRIANGLES") // Daca cubul trebuie desenat
            {
                GL.PushMatrix();              // Salveaza matricea curenta
                GL.Translate(0.0f, 25.0f, 0.0f); // Translatam cubul pe Y ca sa stea pe podea (raza = 25)
                DeseneazaCubHighPoly(25.0f);  // Deseneaza cubul cu subdiviziuni
                GL.PopMatrix();               // Revine la matricea initiala
            }

            // Swap buffers pentru a afisa frame-ul curent
            GlControl1.SwapBuffers();
        }



        private void DeseneazaMarkerLumina(float[] pos, Color col)
        {
            // Salveaza matricea curenta
            GL.PushMatrix();

            // Translateaza marker-ul la pozitia luminii
            GL.Translate(pos[0], pos[1], pos[2]);

            // Dezactiveaza iluminarea pentru ca marker-ul sa fie vizibil
            GL.Disable(EnableCap.Lighting);

            // Seteaza culoarea marker-ului
            GL.Color3(col);

            // Dimensiunea marker-ului (cub mic)
            float s = 2.0f;

            // Incepe desenarea cubului folosind quads
            GL.Begin(PrimitiveType.Quads);

            // Laturile cubului
            GL.Vertex3(-s, -s, s); GL.Vertex3(s, -s, s); GL.Vertex3(s, s, s); GL.Vertex3(-s, s, s);
            GL.Vertex3(-s, -s, -s); GL.Vertex3(-s, s, -s); GL.Vertex3(s, s, -s); GL.Vertex3(s, -s, -s);
            GL.Vertex3(-s, s, -s); GL.Vertex3(-s, s, s); GL.Vertex3(s, s, s); GL.Vertex3(s, s, -s);
            GL.Vertex3(-s, -s, -s); GL.Vertex3(s, -s, -s); GL.Vertex3(s, -s, s); GL.Vertex3(-s, -s, s);
            GL.Vertex3(s, -s, -s); GL.Vertex3(s, s, -s); GL.Vertex3(s, s, s); GL.Vertex3(s, -s, s);
            GL.Vertex3(-s, -s, -s); GL.Vertex3(-s, -s, s); GL.Vertex3(-s, s, s); GL.Vertex3(-s, s, -s);

            // Inchide desenarea
            GL.End();

            // Daca iluminarea este activa, reactiveaz-o
            if (lightON) GL.Enable(EnableCap.Lighting);

            // Revine la matricea initiala
            GL.PopMatrix();
        }

        private void DeseneazaCubHighPoly(float size)
        {
            // Pasul pentru subdiviziuni (mai multe quads pentru fata)
            float step = size / 10.0f;
            float s = size;

            // --- Fata 1 (+Z) Rosu ---
            GL.Color3(Color.Crimson);
            GL.Normal3(0.0f, 0.0f, 1.0f); // Normala pentru iluminare
            for (float y = -s; y < s; y += step)
            {
                for (float x = -s; x < s; x += step)
                {
                    GL.Begin(PrimitiveType.Quads);
                    GL.Vertex3(x, y, s); GL.Vertex3(x + step, y, s); GL.Vertex3(x + step, y + step, s); GL.Vertex3(x, y + step, s);
                    GL.End();
                }
            }

            // --- Fata 2 (-Z) Rosu Inchis ---
            GL.Color3(Color.DarkRed);
            GL.Normal3(0.0f, 0.0f, -1.0f);
            for (float y = -s; y < s; y += step)
            {
                for (float x = -s; x < s; x += step)
                {
                    GL.Begin(PrimitiveType.Quads);
                    GL.Vertex3(x + step, y, -s); GL.Vertex3(x, y, -s); GL.Vertex3(x, y + step, -s); GL.Vertex3(x + step, y + step, -s);
                    GL.End();
                }
            }

            // --- Fata 3 (+Y) Verde ---
            GL.Color3(Color.ForestGreen);
            GL.Normal3(0.0f, 1.0f, 0.0f);
            for (float z = -s; z < s; z += step)
            {
                for (float x = -s; x < s; x += step)
                {
                    GL.Begin(PrimitiveType.Quads);
                    GL.Vertex3(x, s, z + step); GL.Vertex3(x + step, s, z + step); GL.Vertex3(x + step, s, z); GL.Vertex3(x, s, z);
                    GL.End();
                }
            }

            // --- Fata 4 (-Y) Verde Inchis ---
            GL.Color3(Color.DarkGreen);
            GL.Normal3(0.0f, -1.0f, 0.0f);
            for (float z = -s; z < s; z += step)
            {
                for (float x = -s; x < s; x += step)
                {
                    GL.Begin(PrimitiveType.Quads);
                    GL.Vertex3(x, -s, z); GL.Vertex3(x + step, -s, z); GL.Vertex3(x + step, -s, z + step); GL.Vertex3(x, -s, z + step);
                    GL.End();
                }
            }

            // --- Fata 5 (+X) Albastru ---
            GL.Color3(Color.RoyalBlue);
            GL.Normal3(1.0f, 0.0f, 0.0f);
            for (float y = -s; y < s; y += step)
            {
                for (float z = -s; z < s; z += step)
                {
                    GL.Begin(PrimitiveType.Quads);
                    GL.Vertex3(s, y, z); GL.Vertex3(s, y, z + step); GL.Vertex3(s, y + step, z + step); GL.Vertex3(s, y + step, z);
                    GL.End();
                }
            }

            // --- Fata 6 (-X) Albastru Inchis ---
            GL.Color3(Color.Navy);
            GL.Normal3(-1.0f, 0.0f, 0.0f);
            for (float y = -s; y < s; y += step)
            {
                for (float z = -s; z < s; z += step)
                {
                    GL.Begin(PrimitiveType.Quads);
                    GL.Vertex3(-s, y, z + step); GL.Vertex3(-s, y, z); GL.Vertex3(-s, y + step, z); GL.Vertex3(-s, y + step, z + step);
                    GL.End();
                }
            }
        }

        private void DeseneazaAxe()
        {
            // Dezactiveaza iluminarea pentru linii
            GL.Disable(EnableCap.Lighting);

            // Seteaza grosimea liniei
            GL.LineWidth(2.0f);

            // Incepe desenarea liniilor
            GL.Begin(PrimitiveType.Lines);

            // X - Rosu
            GL.Color3(Color.Red); GL.Vertex3(0, 0, 0); GL.Vertex3(150, 0, 0);

            // Y - Galben
            GL.Color3(Color.Yellow); GL.Vertex3(0, 0, 0); GL.Vertex3(0, 150, 0);

            // Z - Verde
            GL.Color3(Color.Green); GL.Vertex3(0, 0, 0); GL.Vertex3(0, 0, 150);

            // Inchide desenarea
            GL.End();

            // Revine la linia standard
            GL.LineWidth(1.0f);

            // Daca iluminarea este activa, reactiveaz-o
            if (lightON) GL.Enable(EnableCap.Lighting);
        }


        // Porneste/opreste iluminarea generala
        private void btnLights_Click(object sender, EventArgs e)
        {
            lightON = !lightON; // Inverseaza starea iluminarii
            btnLights.Text = lightON ? "Iluminare ON" : "Iluminare OFF"; // Actualizeaza textul butonului
            GlControl1.Invalidate(); // Fortaza redesenarea OpenGL
        }

        // Afiseaza numarul maxim de lumini suportate de OpenGL
        private void btnLightsNo_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Max lights: " + GL.GetInteger(GetPName.MaxLights));
        }
        // Reseteaza obiectele din scena (cubul)
        private void btnResetObjects_Click(object sender, EventArgs e)
        {
            setCubeStatus("OFF"); // Dezactiveaza cubul
            GlControl1.Invalidate();
        }
        // Sursa 0
        // Porneste/opreste lumina ambientala
        private void btnLight0_Click(object sender, EventArgs e)
        {
            lightON_0 = !lightON_0;
            btnLight0.Text = lightON_0 ? "Ambient ON" : "Ambient OFF";
            GlControl1.Invalidate();
        }
        // Actualizeaza pozitia luminii 0 cand sliderul X se misca
        private void trackLight0PositionX_Scroll(object sender, EventArgs e)
        {
            UpdateLightsFromTrackbars();
            GlControl1.Invalidate();
        }

        // Actualizeaza pozitia luminii 0 cand sliderul Y se misca
        private void trackLight0PositionY_Scroll(object sender, EventArgs e)
        {
            UpdateLightsFromTrackbars();
            GlControl1.Invalidate();
        }

        // Actualizeaza pozitia luminii 0 cand sliderul Z se misca
        private void trackLight0PositionZ_Scroll(object sender, EventArgs e)
        {
            UpdateLightsFromTrackbars();
            GlControl1.Invalidate();
        }

        // Sursa 1
        // Porneste/opreste lumina difuza
        private void btnLight1_Click(object sender, EventArgs e)
        {
            lightON_1 = !lightON_1;
            if (sender is Button btn) btn.Text = lightON_1 ? "Difuza ON" : "Difuza OFF";
            GlControl1.Invalidate();
        }
        // Actualizeaza pozitia luminii difuze (X)
        private void trackBar3_Scroll(object sender, EventArgs e) { UpdateLightsFromTrackbars(); GlControl1.Invalidate(); }
        // Actualizeaza pozitia luminii difuze (Y)
        private void trackBar2_Scroll(object sender, EventArgs e) { UpdateLightsFromTrackbars(); GlControl1.Invalidate(); }
        // Actualizeaza pozitia luminii difuze (Z)
        private void trackBar1_Scroll(object sender, EventArgs e) { UpdateLightsFromTrackbars(); GlControl1.Invalidate(); }
        private void btnLight1_Click_1(object sender, EventArgs e) { btnLight1_Click(sender, e); }

        // Porneste/opreste lumina speculara
        private void btnLight2_Click(object sender, EventArgs e)
        {
            lightON_2 = !lightON_2;
            if (sender is Button btn) btn.Text = lightON_2 ? "Speculara ON" : "Speculara OFF";
            GlControl1.Invalidate();
        }
        // Actualizeaza pozitia luminii speculare (X)
        private void trackBar6_Scroll(object sender, EventArgs e) { UpdateLightsFromTrackbars(); GlControl1.Invalidate(); }
        // Actualizeaza pozitia luminii speculare (Y)
        private void trackBar5_Scroll(object sender, EventArgs e) { UpdateLightsFromTrackbars(); GlControl1.Invalidate(); }
        // Actualizeaza pozitia luminii speculare (Z)
        private void trackBar4_Scroll(object sender, EventArgs e) { UpdateLightsFromTrackbars(); GlControl1.Invalidate(); }

        private void btnLight2_Click_1(object sender, EventArgs e) { btnLight2_Click(sender, e); }

        // Reseteaza toate luminile la valorile initiale

        private void btnLight0Reset_Click(object sender, EventArgs e)
        {
            trackLight0PositionX.Value = 0; trackLight0PositionY.Value = 0; trackLight0PositionZ.Value = 0;
            trackBar3.Value = 60; trackBar2.Value = 20; trackBar1.Value = 0;
            trackBar6.Value = 0; trackBar5.Value = 60; trackBar4.Value = 20;
            UpdateLightsFromTrackbars(); // Actualizeaza lumini
            GlControl1.Invalidate(); // Redesenare
        }

        // Seteaza control 2D pentru mouse
        private void setControlMouse2D(bool status)
        {
            statusControlMouse2D = status;
            btnMouseControl2D.Text = status ? "2D ON" : "2D OFF";
        }
        // Seteaza control 3D pentru mouse
        private void setControlMouse3D(bool status)
        {
            statusControlMouse3D = status;
            btnMouseControl3D.Text = status ? "3D ON" : "3D OFF";
        }
        // Click 2D mouse
        private void btnMouseControl2D_Click(object sender, EventArgs e)
        {
            if (statusControlMouse2D) setControlMouse2D(false);
            else { setControlMouse3D(false); setControlMouse2D(true); }
        }

        // Click 3D mouse
        private void btnMouseControl3D_Click(object sender, EventArgs e)
        {
            if (statusControlMouse3D) setControlMouse3D(false);
            else { setControlMouse2D(false); setControlMouse3D(true); }
        }
        // Miscare mouse
        private void GlControl1_MouseMove(object sender, MouseEventArgs e)
        {
            if (statusMouseDown)
            {
                mousePos = new Point(e.X, e.Y);
                GlControl1.Invalidate();
            }
        }

        // Mouse apasat
        private void GlControl1_MouseDown(object sender, MouseEventArgs e) { statusMouseDown = true; }
        // Mouse eliberat
        private void GlControl1_MouseUp(object sender, MouseEventArgs e) { statusMouseDown = false; }

        // Modifica distanta
        private void numericCameraDepth_ValueChanged(object sender, EventArgs e)
        {
            camDepth = 1 + ((float)numericCameraDepth.Value) * 0.1f;
            GlControl1.Invalidate();
        }

        // Seteaza afisarea axelor
        private void setControlAxe(bool status)
        {
            statusControlAxe = status;
            btnShowAxes.Text = status ? "Axe Oxyz ON" : "Axe Oxyz OFF";
        }

        // Afiseaza sau nu axele
        private void btnShowAxes_Click(object sender, EventArgs e)
        {
            setControlAxe(!statusControlAxe);
            GlControl1.Invalidate();
        }

        // Cub
        // Seteaza status cub
        private void setCubeStatus(string status) { statusCube = status; }

        // Afiseaza cub folosind quads
        private void btnCubeQ_Click(object sender, EventArgs e) { setCubeStatus("QUADS"); GlControl1.Invalidate(); }

        // Afiseaza cub folosind triangles
        private void btnCubeT_Click(object sender, EventArgs e) { setCubeStatus("TRIANGLES"); GlControl1.Invalidate(); }


        // Controale numerice
        // Modifica pozitia camerei pe X
        private void numericXeye_ValueChanged(object sender, EventArgs e) { eyePosX = (int)numericXeye.Value; GlControl1.Invalidate(); }
        // Modifica pozitia camerei pe Y
        private void numericYeye_ValueChanged(object sender, EventArgs e) { eyePosY = (int)numericYeye.Value; GlControl1.Invalidate(); }
        // Modifica pozitia camerei pe Z
        private void numericZeye_ValueChanged(object sender, EventArgs e) { eyePosZ = (int)numericZeye.Value; GlControl1.Invalidate(); }

        // Lumina 0 ambientala (R)
        private void numericLight0Ambient_Red_ValueChanged(object sender, EventArgs e) { valuesAmbient0[0] = (float)numericLight0Ambient_Red.Value / 100; GlControl1.Invalidate(); }
        // Lumina 0 ambientala (G)
        private void numericLight0Ambient_Green_ValueChanged(object sender, EventArgs e) { valuesAmbient0[1] = (float)numericLight0Ambient_Green.Value / 100; GlControl1.Invalidate(); }
        // Lumina 0 ambientala (B)
        private void numericLight0Ambient_Blue_ValueChanged(object sender, EventArgs e) { valuesAmbient0[2] = (float)numericLight0Ambient_Blue.Value / 100; GlControl1.Invalidate(); }

        // Lumina 1 difuza (R)
        private void numericLight0Difuse_Red_ValueChanged(object sender, EventArgs e) { valuesDiffuse1[0] = (float)numericLight0Difuse_Red.Value / 100; GlControl1.Invalidate(); }
        // Lumina 1 difuza (G)
        private void numericLight0Difuse_Green_ValueChanged(object sender, EventArgs e) { valuesDiffuse1[1] = (float)numericLight0Difuse_Green.Value / 100; GlControl1.Invalidate(); }
        // Lumina 1 difuza (B)
        private void numericLight0Difuse_Blue_ValueChanged(object sender, EventArgs e) { valuesDiffuse1[2] = (float)numericLight0Difuse_Blue.Value / 100; GlControl1.Invalidate(); }

        // Lumina 2 speculara (R)
        private void numericLight0Specular_Red_ValueChanged(object sender, EventArgs e) { valuesSpecular2[0] = (float)numericLight0Specular_Red.Value / 100; GlControl1.Invalidate(); }
        // Lumina 2 speculara (G)
        private void numericLight0Specular_Green_ValueChanged(object sender, EventArgs e) { valuesSpecular2[1] = (float)numericLight0Specular_Green.Value / 100; GlControl1.Invalidate(); }
        // Lumina 2 speculara (B)
        private void numericLight0Specular_Blue_ValueChanged(object sender, EventArgs e) { valuesSpecular2[2] = (float)numericLight0Specular_Blue.Value / 100; GlControl1.Invalidate(); }


        // --- Metode goale pentru a repara erorile ---
        private void label19_Click(object sender, EventArgs e) { }
        private void label20_Click(object sender, EventArgs e) { }
        private void label21_Click(object sender, EventArgs e) { }
        private void label22_Click(object sender, EventArgs e) { }
        private void label23_Click(object sender, EventArgs e) { }
        private void label24_Click(object sender, EventArgs e) { }
        private void label25_Click(object sender, EventArgs e) { }
    }
}