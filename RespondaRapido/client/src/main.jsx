import React from 'react';
import { createRoot } from 'react-dom/client';
import { MotionConfig } from 'motion/react';
import '@fontsource-variable/archivo/wdth.css';
import './shared/base.css';
import { HostApp } from './host/HostApp.jsx';
import { PlayerApp } from './player/PlayerApp.jsx';

const isPhone = location.pathname.replace(/\/$/, '') === '/jogar';
document.documentElement.className = isPhone ? 'is-phone' : 'is-host';
createRoot(document.getElementById('root')).render(
  <MotionConfig reducedMotion="user">{isPhone ? <PlayerApp /> : <HostApp />}</MotionConfig>,
);
