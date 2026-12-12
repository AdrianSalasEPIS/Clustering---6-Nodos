<?php
require_once("config.inc"); require_once("functions.inc"); require_once("util.inc"); require_once("auth.inc"); require_once("filter.inc"); require_once("certs.inc"); require_once("openvpn.inc"); require_once("service-utils.inc");
require_once("/usr/local/pkg/freeradius.inc");
global $config; $config=parse_config(true);
$cas=config_get_path('ca',[]); $ca=null; foreach($cas as $c) if($c['descr']=='CA-VPN-MUNI') $ca=$c;
if(!$ca){ $ca=['refid'=>uniqid(),'descr'=>'CA-VPN-MUNI','trust'=>'disabled','randomserial'=>'enabled'];
 ca_create($ca,2048,3650,['commonName'=>'CA VPN Municipalidad X','countryName'=>'PE','organizationName'=>'Municipalidad X']); $cas[]=$ca; config_set_path('ca',$cas);
 $cert=['refid'=>uniqid(),'descr'=>'Servidor VPN']; cert_create($cert,$ca['refid'],2048,398,['commonName'=>'vpn.muni.local','countryName'=>'PE','organizationName'=>'Municipalidad X'],'server');
 $cs=config_get_path('cert',[]); $cs[]=$cert; config_set_path('cert',$cs); }
foreach(config_get_path('cert',[]) as $c) if($c['descr']=='Servidor VPN') $cert=$c;
$i='installedpackages/';
config_set_path($i.'freeradiusclients/config',[['varclientip'=>'127.0.0.1','varclientipversion'=>'ipaddr','varclientshortname'=>'openvpn','varclientsharedsecret'=>'@@RAD@@','varclientproto'=>'udp','varclientnastype'=>'other','varrequiremessageauthenticator'=>'no','varclientmaxconnections'=>'16','description'=>'VPN local']]);
config_set_path($i.'freeradiusinterfaces/config',[['varinterfaceip'=>'127.0.0.1','varinterfaceport'=>'1812','varinterfacetype'=>'auth','varinterfaceipversion'=>'ipaddr','description'=>'Autenticacion']]);
config_set_path($i.'freeradius/config',[['varusersusername'=>'adm.clu','varuserspassword'=>'','varuserspasswordencryption'=>'Cleartext-Password','varusersmotpenable'=>'on','varusersauthmethod'=>'googleauth','varusersmotpinitsecret'=>'@@TOTP@@','varusersmotppin'=>'0000','varusersmotpoffset'=>'0','description'=>'Administrador del cluster']]);
$as=array_values(array_filter(config_get_path('system/authserver',[]),fn($x)=>$x['name']!='RADIUS-OTP'));
$as[]=['refid'=>uniqid(),'type'=>'radius','name'=>'RADIUS-OTP','radius_protocol'=>'PAP','host'=>'127.0.0.1','radius_nasip_attribute'=>'wan','radius_secret'=>'@@RAD@@','radius_timeout'=>'15','radius_auth_port'=>'1812'];
config_set_path('system/authserver',$as);
$tls=null; foreach(config_get_path('openvpn/openvpn-server',[]) as $s) $tls=$s['tls']; if(!$tls) $tls=base64_encode(openvpn_create_key());
config_set_path('openvpn/openvpn-server',[['vpnid'=>'1','mode'=>'server_user','authmode'=>'RADIUS-OTP','protocol'=>'UDP4','dev_mode'=>'tun','interface'=>'wan','ipaddr'=>'','local_port'=>'1194','description'=>'VPN de administradores','custom_options'=>'auth-gen-token 28800;','tls'=>$tls,'tls_type'=>'crypt','tlsauth_keydir'=>'default','caref'=>$ca['refid'],'crlref'=>'','ocspurl'=>'','certref'=>$cert['refid'],'dh_length'=>'2048','ecdh_curve'=>'none','cert_depth'=>'1','remote_cert_tls'=>'','data_ciphers_fallback'=>'AES-256-GCM','data_ciphers'=>'AES-256-GCM,AES-128-GCM','digest'=>'SHA256','engine'=>'none','tunnel_network'=>'172.30.99.0/24','tunnel_networkv6'=>'','remote_network'=>'','remote_networkv6'=>'','gwredir'=>'','local_network'=>'172.30.50.0/24','local_networkv6'=>'','maxclients'=>'10','connlimit'=>'','allow_compression'=>'no','compression'=>'','passtos'=>'','client2client'=>'','dynamic_ip'=>'yes','topology'=>'subnet','username_as_common_name'=>'enabled','create_gw'=>'v4only','verbosity_level'=>'3','ping_method'=>'keepalive','keepalive_interval'=>'10','keepalive_timeout'=>'60','exit_notify'=>'1','inactive_seconds'=>'0','netbios_enable'=>'']]);
$rs=array_values(array_filter(config_get_path('filter/rule',[]),fn($r)=>strpos($r['descr'],'VPN')===false&&strpos($r['descr'],'R6')===false));
$mk=function($if,$d,$p,$s,$ds,$port='',$t='pass',$log=false){ static $n=1700001000; $n++; $x=['id'=>'','tracker'=>(string)$n,'type'=>$t,'interface'=>$if,'ipprotocol'=>'inet','statetype'=>'keep state','source'=>$s,'destination'=>$ds,'descr'=>$d]; if($p!='any')$x['protocol']=$p; if($port)$x['destination']['port']=$port; if($log)$x['log']=''; return $x; };
array_unshift($rs,
 $mk('wan','Entrada VPN 1194','udp',['any'=>''],['network'=>'wanip'],'1194'),
 $mk('openvpn','R6 VPN a gestion','tcp',['address'=>'172.30.99.0/24'],['network'=>'lan'],'P_VPNADM'),
 $mk('openvpn','R11 VPN denegar el resto','any',['any'=>''],['any'=>''],'','block',true));
config_set_path('filter/rule',$rs);
write_config('VPN de administradores con segundo factor');
copy('/root/otp_muni.py','/usr/local/pkg/googleauth.py'); chmod('/usr/local/pkg/googleauth.py',0755);
freeradius_install_command(); freeradius_settings_resync(); freeradius_users_resync(); freeradius_clients_resync();
openvpn_resync_all(); filter_configure_sync(); sleep(3);
echo is_service_running('radiusd')?"radius OK\n":"radius NO\n"; passthru("sockstat -4l | grep -E '1812|1194'; ifconfig ovpns1 | grep inet");
file_put_contents('/root/vpn_ca.crt',base64_decode($ca['crt'])); file_put_contents('/root/vpn_tls.key',base64_decode($tls));
