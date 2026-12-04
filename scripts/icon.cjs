require('sharp')('assets/logo.svg').resize(512,512).png().toFile('assets/icon.png').catch(e=>{console.error(e);process.exitCode=1;});
