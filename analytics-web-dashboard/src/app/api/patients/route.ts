import { NextResponse } from 'next/server';
import fs from 'fs';
import path from 'path';

export async function GET() {
  try {
    // Determine the Unity persistentDataPath for this specific app
    const userProfile = process.env.USERPROFILE || '';
    const sessionsDir = path.join(userProfile, 'AppData', 'LocalLow', 'DefaultCompany', 'Reflex Drop Sticks', 'sessions');

    if (!fs.existsSync(sessionsDir)) {
      return NextResponse.json({ error: `Sessions directory not found at ${sessionsDir}`, patients: [] });
    }

    const files = fs.readdirSync(sessionsDir);
    const baselineFiles = files.filter(f => f.endsWith('_BASELINE.json'));
    
    const patients = baselineFiles.map(file => {
      const filePath = path.join(sessionsDir, file);
      const content = fs.readFileSync(filePath, 'utf-8');
      return JSON.parse(content);
    });

    return NextResponse.json({ patients });
  } catch (err: any) {
    console.error("Error reading patients:", err);
    return NextResponse.json({ error: err.message, patients: [] }, { status: 500 });
  }
}
