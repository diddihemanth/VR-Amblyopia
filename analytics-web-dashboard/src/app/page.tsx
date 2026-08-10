'use client';

import { useEffect, useState } from 'react';
import { jsPDF } from 'jspdf';
import './page.css';

type BaselineResult = {
  patientID: string;
  patientName: string;
  patientAge: number;
  date: string;
  weakerEye: string;
  confidence: string;
  leftEyeScore: number;
  rightEyeScore: number;
  leftAccuracy: number;
  rightAccuracy: number;
  leftAvgRT: number;
  rightAvgRT: number;
  leftDepthErr: number;
  rightDepthErr: number;
};

export default function AnalyticsDashboard() {
  const [patients, setPatients] = useState<BaselineResult[]>([]);
  const [selectedPatient, setSelectedPatient] = useState<BaselineResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    fetch('/api/patients')
      .then(res => res.json())
      .then(data => {
        if (data.error) {
          setError(data.error);
        } else {
          setPatients(data.patients);
          if (data.patients.length > 0) {
            setSelectedPatient(data.patients[0]);
          }
        }
        setLoading(false);
      })
      .catch(err => {
        setError('Failed to fetch data');
        setLoading(false);
      });
  }, []);

  const handleDownloadReport = () => {
    if (!selectedPatient) return;
    
    const doc = new jsPDF();
    let y = 20;
    
    doc.setFontSize(22);
    doc.setTextColor(37, 42, 52); 
    doc.text("Reflex Analytics - Patient Report", 20, y);
    y += 15;
    
    doc.setFontSize(11);
    doc.setTextColor(100);
    doc.text(`Report Date: ${new Date().toLocaleDateString()}`, 20, y);
    y += 15;
    
    doc.setFontSize(14);
    doc.setTextColor(0);
    doc.text("Patient Information", 20, y);
    y += 8;
    
    doc.setFontSize(11);
    doc.setTextColor(60);
    doc.text(`Name: ${selectedPatient.patientName}`, 20, y); y += 6;
    doc.text(`ID: ${selectedPatient.patientID}`, 20, y); y += 6;
    doc.text(`Age: ${selectedPatient.patientAge}`, 20, y); y += 6;
    doc.text(`Baseline Date: ${selectedPatient.date}`, 20, y); y += 15;
    
    doc.setFontSize(14);
    doc.setTextColor(0);
    doc.text("Diagnosis", 20, y);
    y += 8;
    
    doc.setFontSize(12);
    const diagnosisText = selectedPatient.weakerEye.toLowerCase() === 'none_detected' 
      ? 'No Significant Amblyopia Detected' 
      : `${selectedPatient.weakerEye.toUpperCase()} Eye is Weaker`;
      
    if (selectedPatient.weakerEye.toLowerCase() !== 'none_detected') {
        doc.setTextColor(255, 46, 99); 
    } else {
        doc.setTextColor(60);
    }
    doc.text(diagnosisText, 20, y);
    y += 7;
    doc.setTextColor(60);
    doc.setFontSize(11);
    doc.text(`AI Confidence: ${selectedPatient.confidence.toUpperCase()}`, 20, y);
    y += 15;
    
    doc.setFontSize(14);
    doc.setTextColor(0);
    doc.text("Metrics", 20, y);
    y += 10;
    
    doc.setFontSize(12);
    doc.setTextColor(8, 217, 214); 
    doc.text("LEFT EYE", 20, y);
    doc.setTextColor(255, 46, 99); 
    doc.text("RIGHT EYE", 120, y);
    y += 8;
    
    doc.setTextColor(60);
    doc.setFontSize(11);
    doc.text(`Overall Score: ${selectedPatient.leftEyeScore.toFixed(1)}`, 20, y);
    doc.text(`Overall Score: ${selectedPatient.rightEyeScore.toFixed(1)}`, 120, y);
    y += 6;
    
    doc.text(`Accuracy: ${selectedPatient.leftAccuracy}%`, 20, y);
    doc.text(`Accuracy: ${selectedPatient.rightAccuracy}%`, 120, y);
    y += 6;
    
    doc.text(`Reaction Time: ${selectedPatient.leftAvgRT.toFixed(3)}s`, 20, y);
    doc.text(`Reaction Time: ${selectedPatient.rightAvgRT.toFixed(3)}s`, 120, y);
    y += 6;
    
    doc.text(`Depth Error: ${selectedPatient.leftDepthErr.toFixed(2)}m`, 20, y);
    doc.text(`Depth Error: ${selectedPatient.rightDepthErr.toFixed(2)}m`, 120, y);
    
    doc.save(`Patient_Report_${selectedPatient.patientID}.pdf`);
  };

  if (loading) return <div className="loading">Loading Analytics System...</div>;
  if (error) return <div className="error">Error: {error}</div>;

  return (
    <div className="dashboard-container">
      {/* Sidebar */}
      <div className="sidebar">
        <div className="sidebar-header">
          <h2 className="text-gradient">Reflex Analytics</h2>
          <p>Patient Database</p>
        </div>
        <div className="patient-list">
          {patients.length === 0 ? (
            <p className="no-data">No patient baselines found.</p>
          ) : (
            patients.map((p, i) => (
              <button
                key={i}
                className={`patient-btn ${selectedPatient?.patientID === p.patientID ? 'active' : ''}`}
                onClick={() => setSelectedPatient(p)}
              >
                <div className="patient-name">{p.patientName}</div>
                <div className="patient-date">{p.date.split(' ')[0]}</div>
              </button>
            ))
          )}
        </div>
      </div>

      {/* Main Content */}
      <div className="main-content">
        {selectedPatient ? (
          <div className="animate-fade-in" key={selectedPatient.patientID}>
            
            {/* Header */}
            <div className="content-header glass-panel">
              <div className="header-info">
                <h1>{selectedPatient.patientName}</h1>
                <p>ID: {selectedPatient.patientID} &nbsp;|&nbsp; Age: {selectedPatient.patientAge}</p>
              </div>
              <div className="header-actions" style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: '10px' }}>
                <div className="header-date">
                  Baseline: {selectedPatient.date}
                </div>
                <button onClick={handleDownloadReport} className="download-btn">
                  Download Report
                </button>
              </div>
            </div>

            {/* Diagnosis Banner */}
            <div className={`diagnosis-banner glass-panel ${selectedPatient.weakerEye.toLowerCase() !== 'none_detected' ? 'has-amblyopia' : ''}`}>
              {selectedPatient.weakerEye.toLowerCase() === 'none_detected' ? (
                <h2>NO SIGNIFICANT AMBLYOPIA DETECTED</h2>
              ) : (
                <>
                  <h2>DIAGNOSIS: {selectedPatient.weakerEye.toUpperCase()} EYE IS WEAKER</h2>
                  <p>AI Confidence Level: <strong>{selectedPatient.confidence.toUpperCase()}</strong></p>
                </>
              )}
            </div>

            {/* Metrics Comparison */}
            <div className="metrics-grid">
              
              {/* Left Eye */}
              <div className="eye-card glass-panel left-eye">
                <h3>LEFT EYE</h3>
                <div className="score-circle">
                  <span>{selectedPatient.leftEyeScore.toFixed(1)}</span>
                  <label>Overall Score</label>
                </div>
                
                <div className="stat-row">
                  <span className="stat-label">Accuracy</span>
                  <div className="stat-bar-bg">
                    <div className="stat-bar-fill" style={{width: `${selectedPatient.leftAccuracy}%`}}></div>
                  </div>
                  <span className="stat-value">{selectedPatient.leftAccuracy}%</span>
                </div>
                
                <div className="stat-row">
                  <span className="stat-label">Reaction Time</span>
                  <span className="stat-value">{selectedPatient.leftAvgRT.toFixed(3)}s</span>
                </div>
                
                <div className="stat-row">
                  <span className="stat-label">Depth Error</span>
                  <span className="stat-value">{selectedPatient.leftDepthErr.toFixed(2)}m</span>
                </div>
              </div>

              {/* Right Eye */}
              <div className="eye-card glass-panel right-eye">
                <h3>RIGHT EYE</h3>
                <div className="score-circle">
                  <span>{selectedPatient.rightEyeScore.toFixed(1)}</span>
                  <label>Overall Score</label>
                </div>
                
                <div className="stat-row">
                  <span className="stat-label">Accuracy</span>
                  <div className="stat-bar-bg">
                    <div className="stat-bar-fill" style={{width: `${selectedPatient.rightAccuracy}%`}}></div>
                  </div>
                  <span className="stat-value">{selectedPatient.rightAccuracy}%</span>
                </div>
                
                <div className="stat-row">
                  <span className="stat-label">Reaction Time</span>
                  <span className="stat-value">{selectedPatient.rightAvgRT.toFixed(3)}s</span>
                </div>
                
                <div className="stat-row">
                  <span className="stat-label">Depth Error</span>
                  <span className="stat-value">{selectedPatient.rightDepthErr.toFixed(2)}m</span>
                </div>
              </div>

            </div>

          </div>
        ) : (
          <div className="empty-state">
            Select a patient to view analytics.
          </div>
        )}
      </div>
    </div>
  );
}
